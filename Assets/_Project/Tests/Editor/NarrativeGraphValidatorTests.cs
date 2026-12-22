using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using NarrativeEchoes.Editor.NarrativeGraph;
using NarrativeEchoes.Narrative;

namespace NarrativeEchoes.Narrative.Tests
{
    public class NarrativeGraphValidatorTests
    {
        private NarrativeGraphData _data;

        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<NarrativeGraphData>();

            _data.NarrativeId = "test_narrative";
            _data.StartNodeId = "node_start";
            _data.Nodes = new List<NarrativeNode>
            {
                new StartNode
                {
                    NodeId = "node_start",
                    NextNodeId = "node_dialogue"
                },
                new DialogueNode
                {
                    NodeId = "node_dialogue",
                    NextNodeId = "node_end"
                },
                new EndNode
                {
                    NodeId = "node_end",
                    EndingId = "normal_ending"
                }
            };
        }

        [TearDown]
        public void TearDown()
        {
            if (_data != null)
                Object.DestroyImmediate(_data);
        }

        [Test]
        public void ValidGraph_ReturnsNoIssues()
        {
            List<NarrativeGraphValidator.Issue> issues = NarrativeGraphValidator.Validate(_data);

            Assert.AreEqual(0, issues.Count);
        }

        [Test]
        public void MissingTarget_ReturnsError()
        {
            ((StartNode)_data.Nodes[0]).NextNodeId = "node_missing";

            List<NarrativeGraphValidator.Issue> issues = NarrativeGraphValidator.Validate(_data);

            Assert.IsTrue(issues.Any(issue =>
                issue.Level == NarrativeGraphValidator.Severity.Error &&
                issue.NodeId == "node_start"));
        }

        [Test]
        public void DialogueWithoutNextNode_ReturnsError()
        {
            ((DialogueNode)_data.Nodes[1]).NextNodeId = null;

            List<NarrativeGraphValidator.Issue> issues = NarrativeGraphValidator.Validate(_data);

            Assert.IsTrue(issues.Any(issue =>
                issue.Level == NarrativeGraphValidator.Severity.Error &&
                issue.NodeId == "node_dialogue"));
        }

        [Test]
        public void EndNodeWithoutOutput_ReturnsNoConnectionError()
        {
            List<NarrativeGraphValidator.Issue> issues = NarrativeGraphValidator.Validate(_data);

            Assert.IsFalse(issues.Any(issue =>
                issue.NodeId == "node_end" &&
                issue.Message.Contains("目标节点")));
        }
        [Test]
        public void ChoiceWithoutOptions_ReturnsError()
        {
            var choice = new ChoiceNode
            {
                NodeId = "node_choice"
            };

            ((DialogueNode)_data.Nodes[1]).NextNodeId = "node_choice";
            _data.Nodes.Add(choice);

            List<NarrativeGraphValidator.Issue> issues = NarrativeGraphValidator.Validate(_data);

            Assert.IsTrue(issues.Any(issue =>
                issue.Level == NarrativeGraphValidator.Severity.Error &&
                issue.NodeId == "node_choice"));
        }

        [Test]
        public void ChoiceWithMissingTarget_ReturnsError()
        {
            var choice = new ChoiceNode
            {
                NodeId = "node_choice",
                Options = new List<ChoiceOptionData>
        {
            new ChoiceOptionData
            {
                OptionId = "option_1",
                DisplayText = "继续",
                NextNodeId = "node_missing"
            }
        }
            };

            ((DialogueNode)_data.Nodes[1]).NextNodeId = "node_choice";
            _data.Nodes.Add(choice);

            List<NarrativeGraphValidator.Issue> issues = NarrativeGraphValidator.Validate(_data);

            Assert.IsTrue(issues.Any(issue =>
                issue.Level == NarrativeGraphValidator.Severity.Error &&
                issue.NodeId == "node_choice"));
        }

        [Test]
        public void ConditionWithoutCondition_ReturnsError()
        {
            var condition = new ConditionNode
            {
                NodeId = "node_condition",
                TrueNodeId = "node_end",
                FalseNodeId = "node_end",
                Condition = null
            };

            ((DialogueNode)_data.Nodes[1]).NextNodeId = "node_condition";
            _data.Nodes.Add(condition);

            List<NarrativeGraphValidator.Issue> issues = NarrativeGraphValidator.Validate(_data);

            Assert.IsTrue(issues.Any(issue =>
                issue.Level == NarrativeGraphValidator.Severity.Error &&
                issue.NodeId == "node_condition" &&
                issue.Message.Contains("判断条件")));
        }

        [Test]
        public void EventWithoutNextNode_ReturnsError()
        {
            var eventNode = new EventNode
            {
                NodeId = "node_event",
                NextNodeId = null
            };

            ((DialogueNode)_data.Nodes[1]).NextNodeId = "node_event";
            _data.Nodes.Add(eventNode);

            List<NarrativeGraphValidator.Issue> issues = NarrativeGraphValidator.Validate(_data);

            Assert.IsTrue(issues.Any(issue =>
                issue.Level == NarrativeGraphValidator.Severity.Error &&
                issue.NodeId == "node_event"));
        }

        [Test]
        public void UnreachableNode_ReturnsWarning()
        {
            NarrativeGraphData graph = new NarrativeGraphData
            {
                NarrativeId = "test_narrative",
                StartNodeId = "start"
            };

            StartNode start = new StartNode
            {
                NodeId = "start",
                NextNodeId = "dialogue"
            };

            DialogueNode dialogue = new DialogueNode
            {
                NodeId = "dialogue",
                NextNodeId = "end"
            };

            EndNode end = new EndNode
            {
                NodeId = "end"
            };

            EventNode isolatedNode = new EventNode
            {
                NodeId = "event_isolated"
            };

            graph.Nodes.Add(start);
            graph.Nodes.Add(dialogue);
            graph.Nodes.Add(end);
            graph.Nodes.Add(isolatedNode);

            List<NarrativeGraphValidator.Issue> issues = NarrativeGraphValidator.Validate(graph);

            Assert.That(
                issues.Exists(issue =>
                    issue.Level == NarrativeGraphValidator.Severity.Warning &&
                    issue.NodeId == "event_isolated"),
                Is.True);
        }

        [Test]
        public void ChoiceBothBranches_AreReachable()
        {
            NarrativeGraphData graph = new NarrativeGraphData
            {
                NarrativeId = "test_narrative",
                StartNodeId = "start"
            };

            StartNode start = new StartNode
            {
                NodeId = "start",
                NextNodeId = "choice"
            };

            ChoiceNode choice = new ChoiceNode
            {
                NodeId = "choice"
            };

            choice.Options.Add(new ChoiceOptionData
            {
                OptionId = "option_1",
                DisplayText = "Option 1",
                NextNodeId = "dialogue_1"
            });

            choice.Options.Add(new ChoiceOptionData
            {
                OptionId = "option_2",
                DisplayText = "Option 2",
                NextNodeId = "dialogue_2"
            });

            DialogueNode dialogue1 = new DialogueNode
            {
                NodeId = "dialogue_1",
                NextNodeId = "end"
            };

            DialogueNode dialogue2 = new DialogueNode
            {
                NodeId = "dialogue_2",
                NextNodeId = "end"
            };

            EndNode end = new EndNode
            {
                NodeId = "end"
            };

            graph.Nodes.Add(start);
            graph.Nodes.Add(choice);
            graph.Nodes.Add(dialogue1);
            graph.Nodes.Add(dialogue2);
            graph.Nodes.Add(end);

            List<NarrativeGraphValidator.Issue> issues = NarrativeGraphValidator.Validate(graph);

            Assert.That(
                issues.Exists(issue =>
                    issue.Level == NarrativeGraphValidator.Severity.Warning),
                Is.False);
        }
        [Test]
        public void ConditionBothBranches_AreReachable()
        {
            NarrativeGraphData graph = new NarrativeGraphData
            {
                NarrativeId = "test_narrative",
                StartNodeId = "start"
            };

            StartNode start = new StartNode
            {
                NodeId = "start",
                NextNodeId = "condition"
            };

            ConditionNode condition = new ConditionNode
            {
                NodeId = "condition",
                TrueNodeId = "dialogue_true",
                FalseNodeId = "dialogue_false",
                Condition = new AttributeCondition()
            };

            DialogueNode dialogueTrue = new DialogueNode
            {
                NodeId = "dialogue_true",
                NextNodeId = "end"
            };

            DialogueNode dialogueFalse = new DialogueNode
            {
                NodeId = "dialogue_false",
                NextNodeId = "end"
            };

            EndNode end = new EndNode
            {
                NodeId = "end"
            };

            graph.Nodes.Add(start);
            graph.Nodes.Add(condition);
            graph.Nodes.Add(dialogueTrue);
            graph.Nodes.Add(dialogueFalse);
            graph.Nodes.Add(end);

            List<NarrativeGraphValidator.Issue> issues = NarrativeGraphValidator.Validate(graph);

            Assert.That(
                issues.Exists(issue =>
                    issue.Level == NarrativeGraphValidator.Severity.Warning),
                Is.False);
        }
        [Test]
        public void Cycle_DoesNotCauseInfiniteLoop()
        {
            NarrativeGraphData graph = new NarrativeGraphData
            {
                NarrativeId = "test_narrative",
                StartNodeId = "start"
            };

            StartNode start = new StartNode
            {
                NodeId = "start",
                NextNodeId = "dialogue_1"
            };

            DialogueNode dialogue1 = new DialogueNode
            {
                NodeId = "dialogue_1",
                NextNodeId = "dialogue_2"
            };

            DialogueNode dialogue2 = new DialogueNode
            {
                NodeId = "dialogue_2",
                NextNodeId = "dialogue_1"
            };

            graph.Nodes.Add(start);
            graph.Nodes.Add(dialogue1);
            graph.Nodes.Add(dialogue2);

            List<NarrativeGraphValidator.Issue> issues = NarrativeGraphValidator.Validate(graph);

            Assert.That(
                issues.Exists(issue =>
                    issue.Level == NarrativeGraphValidator.Severity.Warning),
                Is.False);
        }
    }
}