using System.Collections.Generic;
using System.Linq;
using NarrativeEchoes.Narrative;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace NarrativeEchoes.Editor.NarrativeGraph
{
    /// <summary>
    /// 叙事节点的公共视觉表示。
    /// </summary>
    public class NarrativeNodeView : Node
    {
        private readonly NarrativeGraphData _graphData;
        private readonly NarrativeGraphView _graphView;
        private readonly Label _summaryLabel;

        /// <summary>
        /// 当前视觉节点对应的真实叙事数据。
        /// </summary>
        public NarrativeNode NodeData { get; }

        /// <summary>
        /// 创建叙事节点的基础视觉结构。
        /// </summary>
        public NarrativeNodeView(NarrativeNode nodeData, NarrativeGraphData graphData, NarrativeGraphView graphView = null)
        {
            NodeData = nodeData;
            _graphData = graphData;
            _graphView = graphView;
            title = GetNodeTitle(nodeData);

            Label nodeIdLabel = new Label($"Node ID: {nodeData.NodeId}");
            _summaryLabel = new Label(GetNodeSummary(nodeData));

            mainContainer.Add(nodeIdLabel);
            mainContainer.Add(_summaryLabel);

            BuildEditableFields(nodeData);
            BuildPorts(nodeData);
            RefreshPorts();
            RefreshExpandedState();
        }

        /// <summary>
        /// 节点数据发生变化后刷新摘要文本。
        /// </summary>
        public void RefreshSummary()
        {
            if (_summaryLabel != null)
            {
                _summaryLabel.text = GetNodeSummary(NodeData);
            }
        }

        /// <summary>
        /// 为可编辑的节点类型创建属性输入框。
        /// </summary>
        private void BuildEditableFields(NarrativeNode nodeData)
        {
            switch (nodeData)
            {
                case DialogueNode dialogueNode:
                    BuildDialogueFields(dialogueNode);
                    break;
                case ChoiceNode choiceNode:
                    BuildChoiceFields(choiceNode);
                    break;
                case EndNode endNode:
                    BuildEndingField(endNode);
                    break;
            }
        }

        /// <summary>
        /// 创建 Dialogue 节点的说话人与正文输入框。
        /// </summary>
        private void BuildDialogueFields(DialogueNode dialogueNode)
        {
            TextField speakerField = CreateTextField("Speaker", dialogueNode.Speaker);
            speakerField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(_graphData, "Edit Dialogue Speaker");
                dialogueNode.Speaker = evt.newValue;
                MarkGraphDirty();
            });

            TextField textField = CreateTextField("Text", dialogueNode.Text);
            textField.multiline = true;
            textField.style.minHeight = 54;
            textField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(_graphData, "Edit Dialogue Text");
                dialogueNode.Text = evt.newValue;
                MarkGraphDirty();
            });

            mainContainer.Add(speakerField);
            mainContainer.Add(textField);
        }

        /// <summary>
        /// 创建 Choice 节点每个选项的显示文本输入框，并提供选项增删按钮。
        /// </summary>
        private void BuildChoiceFields(ChoiceNode choiceNode)
        {
            int optionCount = choiceNode.Options == null ? 0 : choiceNode.Options.Count;

            for (int i = 0; i < optionCount; i++)
            {
                ChoiceOptionData option = choiceNode.Options[i];
                if (option == null)
                {
                    continue;
                }

                int optionIndex = i;
                TextField optionField = CreateTextField($"Option {i + 1}", option.DisplayText);
                optionField.style.flexGrow = 1;
                optionField.RegisterValueChangedCallback(evt =>
                    OnChoiceDisplayTextChanged(choiceNode, optionIndex, evt.newValue));

                Button removeButton = new Button(() => OnRemoveChoiceOptionClicked(choiceNode, optionIndex));
                removeButton.text = "×";
                removeButton.tooltip = "删除该选项";
                removeButton.style.width = 22;
                removeButton.style.marginLeft = 4;
                removeButton.style.marginBottom = 2;

                VisualElement optionRow = new VisualElement();
                optionRow.style.flexDirection = FlexDirection.Row;
                optionRow.style.alignItems = Align.Center;
                optionRow.Add(optionField);
                optionRow.Add(removeButton);
                mainContainer.Add(optionRow);
            }

            if (optionCount == 0)
            {
                Label emptyLabel = new Label("暂无选项，点击下方按钮添加");
                emptyLabel.style.unityFontStyleAndWeight = FontStyle.Italic;
                mainContainer.Add(emptyLabel);
            }

            Button addButton = new Button(() => OnAddChoiceOptionClicked(choiceNode));
            addButton.text = "+ 添加选项";
            addButton.style.marginTop = 4;
            mainContainer.Add(addButton);
        }

        /// <summary>
        /// 在 Choice 节点末尾追加一个空选项，并安排重建节点视图以生成新端口。
        /// </summary>
        private void OnAddChoiceOptionClicked(ChoiceNode choiceNode)
        {
            Undo.RecordObject(_graphData, "Add Choice Option");

            if (choiceNode.Options == null)
            {
                choiceNode.Options = new List<ChoiceOptionData>();
            }

            choiceNode.Options.Add(new ChoiceOptionData
            {
                OptionId = GenerateUniqueOptionId(choiceNode),
                DisplayText = string.Empty,
                NextNodeId = string.Empty
            });

            MarkGraphDirty();
            ScheduleGraphRebuild();
        }

        /// <summary>
        /// 删除 Choice 节点的指定选项，并安排重建节点视图以移除对应端口。
        /// </summary>
        private void OnRemoveChoiceOptionClicked(ChoiceNode choiceNode, int optionIndex)
        {
            if (choiceNode.Options == null || optionIndex < 0 || optionIndex >= choiceNode.Options.Count)
            {
                return;
            }

            Undo.RecordObject(_graphData, "Remove Choice Option");
            choiceNode.Options.RemoveAt(optionIndex);
            MarkGraphDirty();
            ScheduleGraphRebuild();
        }

        /// <summary>
        /// 生成在当前 Choice 节点内唯一的稳定 OptionId。
        /// </summary>
        private static string GenerateUniqueOptionId(ChoiceNode choiceNode)
        {
            int suffix = 1;
            while (true)
            {
                string candidate = $"option_{suffix}";
                bool exists = choiceNode.Options != null
                    && choiceNode.Options.Exists(option => option != null && option.OptionId == candidate);

                if (!exists)
                {
                    return candidate;
                }

                suffix++;
            }
        }

        /// <summary>
        /// 延后到下一次界面刷新时重建画布，避免在按钮回调中移除当前节点视图。
        /// </summary>
        private void ScheduleGraphRebuild()
        {
            if (_graphView == null)
            {
                return;
            }

            _graphView.schedule.Execute(() => _graphView.RebuildFromData());
        }

        /// <summary>
        /// 创建 End 节点的结局标识输入框。
        /// </summary>
        private void BuildEndingField(EndNode endNode)
        {
            TextField endingField = CreateTextField("EndingId", endNode.EndingId);
            endingField.RegisterValueChangedCallback(evt =>
            {
                Undo.RecordObject(_graphData, "Edit Ending Id");
                endNode.EndingId = evt.newValue;
                MarkGraphDirty();
            });
            mainContainer.Add(endingField);
        }

        /// <summary>
        /// 处理 Choice 选项显示文本变化，并同步输出端口名称。
        /// </summary>
        private void OnChoiceDisplayTextChanged(ChoiceNode choiceNode, int optionIndex, string newValue)
        {
            if (choiceNode.Options == null || optionIndex < 0 || optionIndex >= choiceNode.Options.Count || choiceNode.Options[optionIndex] == null)
            {
                return;
            }

            Undo.RecordObject(_graphData, "Edit Choice Option");
            choiceNode.Options[optionIndex].DisplayText = newValue;
            UpdateChoicePortName(optionIndex, newValue);
            MarkGraphDirty();
        }

        /// <summary>
        /// 按选项序号找到对应输出端口并更新其显示名。
        /// </summary>
        private void UpdateChoicePortName(int optionIndex, string displayText)
        {
            string fieldName = $"Options[{optionIndex}].NextNodeId";
            Port optionPort = outputContainer.Children().OfType<Port>()
                .FirstOrDefault(port => (port.userData as string) == fieldName);

            if (optionPort == null)
            {
                return;
            }

            optionPort.portName = string.IsNullOrWhiteSpace(displayText)
                ? $"Option {optionIndex + 1}"
                : displayText;
            RefreshPorts();
        }

        /// <summary>
        /// 标记资产已修改并刷新节点摘要。
        /// </summary>
        private void MarkGraphDirty()
        {
            if (_graphData != null)
            {
                EditorUtility.SetDirty(_graphData);
            }

            RefreshSummary();
        }

        /// <summary>
        /// 创建一个统一的节点属性输入框。
        /// </summary>
        private static TextField CreateTextField(string label, string initialValue)
        {
            TextField field = new TextField(label);
            field.value = initialValue ?? string.Empty;
            field.style.marginBottom = 2;
            return field;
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
