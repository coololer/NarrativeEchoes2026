using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using System;
using System.Text.RegularExpressions;
using UnityEngine.TestTools;

namespace NarrativeEchoes.Narrative.Tests
{
    public sealed class NarrativeExecutorTests
    {
        private NarrativeExecutor _executor;
        private GameContext _context;
        private NarrativeGraphData _graph;

        [SetUp]
        public void SetUp()
        {
            // 这些测试不依赖角色、背包和任务的具体状态。
            _context = new GameContext(null, null, null);
            _executor = new NarrativeExecutor(_context);
            _graph = ScriptableObject.CreateInstance<NarrativeGraphData>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_graph != null)
            {
                UnityEngine.Object.DestroyImmediate(_graph);
            }
        }

        [Test]
        public void StartNarrative_StartToDialogue_WaitsForDialogue()
        {
            // Arrange
            SetGraph(
                new StartNode { NodeId = "start", NextNodeId = "dialogue" },
                new DialogueNode
                {
                    NodeId = "dialogue",
                    Speaker = "NPC",
                    Text = "Hello",
                    NextNodeId = "end"
                },
                new EndNode { NodeId = "end" });

            // Act
            NarrativeExecutionResult result = _executor.StartNarrative(_graph);

            // Assert
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(NarrativeExecutionState.WaitingForDialogue, _executor.State);
            Assert.AreEqual("dialogue", _executor.CurrentNodeId);
            Assert.AreEqual("Hello", _executor.CurrentDialogue.Text);
        }

        [Test]
        public void Continue_DialogueToEnd_CompletesNarrative()
        {
            // Arrange
            SetGraph(
                new StartNode { NodeId = "start", NextNodeId = "dialogue" },
                new DialogueNode
                {
                    NodeId = "dialogue",
                    Text = "Hello",
                    NextNodeId = "end"
                },
                new EndNode { NodeId = "end" });

            _executor.StartNarrative(_graph);

            // Act
            NarrativeExecutionResult result = _executor.Continue();

            // Assert
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(NarrativeExecutionState.Completed, _executor.State);
            Assert.IsNull(_executor.CurrentDialogue);
        }

        [Test]
        public void StartNarrative_AutomaticNodes_ExecutesUntilEnd()
        {
            // Arrange
            SetGraph(
                new StartNode { NodeId = "start", NextNodeId = "jump" },
                new JumpNode { NodeId = "jump", TargetNodeId = "end" },
                new EndNode { NodeId = "end" });

            // Act
            NarrativeExecutionResult result = _executor.StartNarrative(_graph);

            // Assert
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(NarrativeExecutionState.Completed, _executor.State);
        }

        [Test]
        public void SelectChoice_ValidOption_ContinuesToSelectedNode()
        {
            // Arrange
            SetGraph(
                new StartNode { NodeId = "start", NextNodeId = "choice" },
                new ChoiceNode
                {
                    NodeId = "choice",
                    Options = new List<ChoiceOptionData>
                    {
                        new ChoiceOptionData
                        {
                            OptionId = "option_a",
                            DisplayText = "Option A",
                            NextNodeId = "dialogue_a"
                        },
                        new ChoiceOptionData
                        {
                            OptionId = "option_b",
                            DisplayText = "Option B",
                            NextNodeId = "dialogue_b"
                        }
                    }
                },
                new DialogueNode
                {
                    NodeId = "dialogue_a",
                    Text = "You selected A",
                    NextNodeId = "end"
                },
                new DialogueNode
                {
                    NodeId = "dialogue_b",
                    Text = "You selected B",
                    NextNodeId = "end"
                },
                new EndNode { NodeId = "end" });

            _executor.StartNarrative(_graph);
            Assert.AreEqual(NarrativeExecutionState.WaitingForChoice, _executor.State);

            // Act
            NarrativeExecutionResult result = _executor.SelectChoice("option_b");

            // Assert
            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(NarrativeExecutionState.WaitingForDialogue, _executor.State);
            Assert.AreEqual("You selected B", _executor.CurrentDialogue.Text);
        }

        [Test]
        public void SelectChoice_InvalidOption_KeepsWaitingForChoice()
        {
            // Arrange
            SetGraph(
                new StartNode { NodeId = "start", NextNodeId = "choice" },
                new ChoiceNode
                {
                    NodeId = "choice",
                    Options = new List<ChoiceOptionData>
                    {
                        new ChoiceOptionData
                        {
                            OptionId = "valid",
                            DisplayText = "Valid",
                            NextNodeId = "end"
                        }
                    }
                },
                new EndNode { NodeId = "end" });

            _executor.StartNarrative(_graph);

            // Act
            NarrativeExecutionResult result = _executor.SelectChoice("invalid");

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual(NarrativeExecutionState.WaitingForChoice, _executor.State);
            Assert.IsNotNull(_executor.CurrentChoice);
        }

        [Test]
        public void ConditionNode_TrueCondition_UsesTrueBranch()
        {
            // Arrange
            SetGraph(
                new StartNode { NodeId = "start", NextNodeId = "condition" },
                new ConditionNode
                {
                    NodeId = "condition",
                    Condition = new FixedCondition(true),
                    TrueNodeId = "true_dialogue",
                    FalseNodeId = "false_dialogue"
                },
                new DialogueNode
                {
                    NodeId = "true_dialogue",
                    Text = "True branch",
                    NextNodeId = "end"
                },
                new DialogueNode
                {
                    NodeId = "false_dialogue",
                    Text = "False branch",
                    NextNodeId = "end"
                },
                new EndNode { NodeId = "end" });

            // Act
            _executor.StartNarrative(_graph);

            // Assert
            Assert.AreEqual("True branch", _executor.CurrentDialogue.Text);
        }

        [Test]
        public void ConditionNode_FalseCondition_UsesFalseBranch()
        {
            // Arrange
            SetGraph(
                new StartNode { NodeId = "start", NextNodeId = "condition" },
                new ConditionNode
                {
                    NodeId = "condition",
                    Condition = new FixedCondition(false),
                    TrueNodeId = "true_dialogue",
                    FalseNodeId = "false_dialogue"
                },
                new DialogueNode
                {
                    NodeId = "true_dialogue",
                    Text = "True branch",
                    NextNodeId = "end"
                },
                new DialogueNode
                {
                    NodeId = "false_dialogue",
                    Text = "False branch",
                    NextNodeId = "end"
                },
                new EndNode { NodeId = "end" });

            // Act
            _executor.StartNarrative(_graph);

            // Assert
            Assert.AreEqual("False branch", _executor.CurrentDialogue.Text);
        }

        [Test]
        public void EventNode_ExecutesActions()
        {
            // Arrange
            CountingAction.ExecutionCount = 0;

            SetGraph(
                new StartNode { NodeId = "start", NextNodeId = "event" },
                new EventNode
                {
                    NodeId = "event",
                    Actions = new List<IStoryAction>
                    {
                        new CountingAction()
                    },
                    NextNodeId = "end"
                },
                new EndNode { NodeId = "end" });

            // Act
            _executor.StartNarrative(_graph);

            // Assert
            Assert.AreEqual(1, CountingAction.ExecutionCount);
            Assert.AreEqual(NarrativeExecutionState.Completed, _executor.State);
        }

        [Test]
        public void StartNarrative_JumpLoop_FailsAtStepLimit()
        {
            // Arrange
            SetGraph(
                new StartNode { NodeId = "start", NextNodeId = "loop" },
                new JumpNode { NodeId = "loop", TargetNodeId = "loop" });

            // Act
            NarrativeExecutionResult result = _executor.StartNarrative(_graph);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual(NarrativeExecutionState.Failed, _executor.State);
        }

        [Test]
        public void StartNarrative_MissingStartNode_Fails()
        {
            // Arrange
            SetGraph(new EndNode { NodeId = "end" });
            _graph.StartNodeId = "missing";

            // Act
            NarrativeExecutionResult result = _executor.StartNarrative(_graph);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual(NarrativeExecutionState.Failed, _executor.State);
        }

        [Test]
        public void StartNarrative_DuplicateNodeIds_Fails()
        {
            // Arrange
            SetGraph(
                new StartNode { NodeId = "start", NextNodeId = "end" },
                new EndNode { NodeId = "end" },
                new EndNode { NodeId = "end" });

            // Act
            NarrativeExecutionResult result = _executor.StartNarrative(_graph);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual(NarrativeExecutionState.Failed, _executor.State);
        }

        [Test]
        public void Continue_WhenNotWaitingForDialogue_ReturnsFailure()
        {
            // Arrange
            SetGraph(
                new StartNode { NodeId = "start", NextNodeId = "end" },
                new EndNode { NodeId = "end" });

            _executor.StartNarrative(_graph);

            // Act
            NarrativeExecutionResult result = _executor.Continue();

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual(NarrativeExecutionState.Completed, _executor.State);
        }
        [Test]
        public void EventNode_ActionThrows_ExecutorEntersFailedState()
        {
            // Arrange
            SetGraph(
                new StartNode { NodeId = "start", NextNodeId = "event" },
                new EventNode { NodeId = "event",
                Actions=new List<IStoryAction> { new ThrowingAction()},
                NextNodeId="end"
                },
            new EndNode { NodeId = "end" });
            // 动作异常由 Debug.LogException 记录，随后 Fail 输出一条警告日志
            LogAssert.Expect(
                LogType.Exception,
                new Regex("Narrative test exception"));
            LogAssert.Expect(
                LogType.Warning,
                new Regex("叙事执行发生异常"));

            // Act
            NarrativeExecutionResult result = _executor.StartNarrative(_graph);

            // Assert
            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual(NarrativeExecutionState.Failed, _executor.State);
            Assert.IsNull(_executor.CurrentDialogue);
            Assert.IsNull(_executor.CurrentChoice);
            Assert.IsNull(_executor.CurrentNodeId);
        }

        private void SetGraph(params NarrativeNode[] nodes)
        {
            _graph.NarrativeId = "test_narrative";
            _graph.StartNodeId = "start";
            _graph.Nodes = new List<NarrativeNode>(nodes);
        }

        private sealed class FixedCondition : ICondition
        {
            private readonly bool _result;

            public FixedCondition(bool result)
            {
                _result = result;
            }

            public bool Evaluate(GameContext context)
            {
                return _result;
            }
        }

        private sealed class CountingAction : IStoryAction
        {
            public static int ExecutionCount;

            public void Execute(GameContext context)
            {
                ExecutionCount++;
            }
        }
        private sealed class ThrowingAction : IStoryAction
        {
            public void Execute(GameContext context)
            {
                throw new InvalidOperationException("Narrative test exception");
            }
        }
    }
}