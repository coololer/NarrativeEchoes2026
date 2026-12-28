using System;
using System.Collections.Generic;
using UnityEngine;

namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 负责解释并推进叙事图中的节点。
    /// </summary>
    public sealed class NarrativeExecutor
    {
        private const int MaxAutoExecuteSteps = 100;

        private NarrativeGraphData _graph;
        private GameContext _context;

        private readonly Dictionary<string, NarrativeNode> _nodeLookup = new Dictionary<string, NarrativeNode>();

        /// <summary>当前叙事执行状态。</summary>
        public NarrativeExecutionState State { get; private set; }

        /// <summary>当前正在执行的节点 ID。</summary>
        public string CurrentNodeId { get; private set; }

        /// <summary>当前等待显示的对话节点。</summary>
        public DialogueNode CurrentDialogue { get; private set; }

        /// <summary>当前等待玩家选择的节点。</summary>
        public ChoiceNode CurrentChoice { get; private set; }

        /// <summary>
        /// 最近一次正常走到 End 节点时声明的结局 ID；
        /// 未声明结局、尚未结束或已重新开始 / 中止 / 失败时为空字符串。
        /// </summary>
        public string ReachedEndingId { get; private set; } = string.Empty;

        /// <summary>
        /// 创建叙事执行器。
        /// </summary>
        public NarrativeExecutor(GameContext context)
        {
            _context = context;
            State = NarrativeExecutionState.Idle;
        }

        /// <summary>
        /// 启动一份叙事图。
        /// </summary>
        public NarrativeExecutionResult StartNarrative(NarrativeGraphData graph)
        {
            if (State == NarrativeExecutionState.Running

                || State == NarrativeExecutionState.WaitingForDialogue
                || State == NarrativeExecutionState.WaitingForChoice)
            {
                return NarrativeExecutionResult.Failure("当前已有叙事正在执行。");
            }

            if (graph == null)
            {
                return Fail("叙事图为空。");
            }

            if (_context == null)
            {
                return Fail("GameContext 为空。");
            }

            _graph = graph;
            _nodeLookup.Clear();
            ClearWaitingNodes();
            ReachedEndingId = string.Empty;

            if (!BuildNodeLookup())
            {
                return Fail("叙事图存在空节点或重复节点 ID。");
            }

            if (string.IsNullOrWhiteSpace(_graph.StartNodeId)

                || !_nodeLookup.TryGetValue(_graph.StartNodeId, out NarrativeNode startNode)
                || !(startNode is StartNode start))
            {
                return Fail("找不到有效的 Start 节点。");
            }

            CurrentNodeId = start.NodeId;
            State = NarrativeExecutionState.Running;

            return ExecuteFromCurrentNode();
        }

        /// <summary>
        /// 推进当前对话节点。
        /// </summary>
        public NarrativeExecutionResult Continue()
        {
            if (State != NarrativeExecutionState.WaitingForDialogue || CurrentDialogue == null)
            {
                return NarrativeExecutionResult.Failure("当前不在等待对话状态。");
            }

            CurrentNodeId = CurrentDialogue.NextNodeId;
            CurrentDialogue = null;
            State = NarrativeExecutionState.Running;

            return ExecuteFromCurrentNode();
        }

        /// <summary>
        /// 选择当前 Choice 节点中的一个选项。
        /// </summary>
        public NarrativeExecutionResult SelectChoice(string optionId)
        {
            if (State != NarrativeExecutionState.WaitingForChoice || CurrentChoice == null)
            {
                return NarrativeExecutionResult.Failure("当前不在等待选择状态。");
            }

            if (string.IsNullOrWhiteSpace(optionId))
            {
                return NarrativeExecutionResult.Failure("选项 ID 不能为空。");
            }

            ChoiceOptionData selectedOption = null;
            foreach (ChoiceOptionData option in CurrentChoice.Options)
            {
                if (option != null && option.OptionId == optionId)
                {
                    selectedOption = option;
                    break;
                }
            }

            if (selectedOption == null)
            {
                return NarrativeExecutionResult.Failure("找不到指定的选项。");
            }

            CurrentNodeId = selectedOption.NextNodeId;
            CurrentChoice = null;
            State = NarrativeExecutionState.Running;

            return ExecuteFromCurrentNode();
        }

        /// <summary>
        /// 主动终止当前叙事。
        /// </summary>
        public void StopNarrative()
        {
            ClearWaitingNodes();
            CurrentNodeId = null;
            _graph = null;
            _nodeLookup.Clear();
            ReachedEndingId = string.Empty;
            State = NarrativeExecutionState.Cancelled;
        }

        private NarrativeExecutionResult ExecuteFromCurrentNode()
        {
            try
            {
                int executedSteps = 0;

                while (State == NarrativeExecutionState.Running)
                {
                    if (executedSteps >= MaxAutoExecuteSteps)
                    {
                        return Fail("自动执行节点超过步数上限，可能存在循环。");
                    }

                    executedSteps++;

                    if (string.IsNullOrWhiteSpace(CurrentNodeId)

                        || !_nodeLookup.TryGetValue(CurrentNodeId, out NarrativeNode node))
                    {
                        return Fail($"找不到节点：{CurrentNodeId}");
                    }

                    if (node is StartNode start)
                    {
                        CurrentNodeId = start.NextNodeId;
                    }
                    else if (node is DialogueNode dialogue)
                    {
                        CurrentDialogue = dialogue;
                        State = NarrativeExecutionState.WaitingForDialogue;
                    }
                    else if (node is ChoiceNode choice)
                    {
                        if (choice.Options == null || choice.Options.Count == 0)
                        {
                            return Fail("Choice 节点没有可用选项。");
                        }

                        CurrentChoice = choice;
                        State = NarrativeExecutionState.WaitingForChoice;
                    }
                    else if (node is ConditionNode condition)
                    {
                        if (condition.Condition == null)
                        {
                            return Fail("Condition 节点没有配置条件。");
                        }

                        CurrentNodeId = condition.Condition.Evaluate(_context)
                            ? condition.TrueNodeId
                            : condition.FalseNodeId;
                    }
                    else if (node is EventNode eventNode)
                    {
                        if (eventNode.Actions != null)
                        {
                            foreach (IStoryAction action in eventNode.Actions)
                            {
                                if (action == null)
                                {
                                    return Fail("Event 节点包含空动作。");
                                }

                                action.Execute(_context);
                            }
                        }

                        CurrentNodeId = eventNode.NextNodeId;
                    }
                    else if (node is JumpNode jump)
                    {
                        CurrentNodeId = jump.TargetNodeId;
                    }
                    else if (node is EndNode end)
                    {
                        ClearWaitingNodes();
                        CurrentNodeId = null;
                        ReachedEndingId = end.EndingId ?? string.Empty;
                        State = NarrativeExecutionState.Completed;
                    }
                    else
                    {
                        return Fail($"不支持的节点类型：{node.GetType().Name}");
                    }
                }

                return NarrativeExecutionResult.Success();
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                return Fail($"叙事执行发生异常：{exception.Message}");
            }
        }

        private bool BuildNodeLookup()
        {
            if (_graph.Nodes == null || _graph.Nodes.Count == 0)
            {
                return false;
            }

            foreach (NarrativeNode node in _graph.Nodes)
            {
                if (node == null || string.IsNullOrWhiteSpace(node.NodeId))
                {
                    return false;
                }

                if (_nodeLookup.ContainsKey(node.NodeId))
                {
                    return false;
                }

                _nodeLookup.Add(node.NodeId, node);
            }

            return true;
        }

        private NarrativeExecutionResult Fail(string message)
        {
            ClearWaitingNodes();
            CurrentNodeId = null;
            ReachedEndingId = string.Empty;
            State = NarrativeExecutionState.Failed;
            Debug.LogWarning($"[Narrative] {message}");

            return NarrativeExecutionResult.Failure(message);
        }

        private void ClearWaitingNodes()
        {
            CurrentDialogue = null;
            CurrentChoice = null;
        }
    }
}