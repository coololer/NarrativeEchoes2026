using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace NarrativeEchoes.Narrative.Tests
{
    /// <summary>
    /// 叙事图节点查找与配置校验测试。
    /// </summary>
    public class NarrativeGraphDataTests
    {
        private NarrativeGraphData _data;

        [SetUp]
        public void SetUp()
        {
            _data = ScriptableObject.CreateInstance<NarrativeGraphData>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_data != null)
            {
                Object.DestroyImmediate(_data);
            }
        }

        [Test]
        public void TryGetNode_ExistingId_ReturnsNode()
        {
            // Arrange
            DialogueNode dialogue = new DialogueNode
            {
                NodeId = "node_dialogue",
                Speaker = "守卫"
            };
            _data.Nodes.Add(dialogue);

            // Act
            bool found = _data.TryGetNode("node_dialogue", out NarrativeNode result);

            // Assert
            Assert.IsTrue(found);
            Assert.AreSame(dialogue, result);
        }

        [Test]
        public void TryGetNode_MissingId_ReturnsFalse()
        {
            // Act
            bool found = _data.TryGetNode("node_missing", out NarrativeNode result);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(result);
        }

        [Test]
        public void TryGetNode_EmptyId_ReturnsFalse()
        {
            // Act
            bool found = _data.TryGetNode(string.Empty, out NarrativeNode result);

            // Assert
            Assert.IsFalse(found);
            Assert.IsNull(result);
        }

        [Test]
        public void ValidConfiguration_ReturnsNoErrors()
        {
            // Arrange
            MakeValidConfiguration();

            // Act
            List<string> errors = _data.ValidateConfiguration();

            // Assert
            Assert.AreEqual(0, errors.Count);
        }

        [Test]
        public void EmptyNarrativeId_ReturnsError()
        {
            // Arrange
            MakeValidConfiguration();
            _data.NarrativeId = string.Empty;

            // Act
            List<string> errors = _data.ValidateConfiguration();

            // Assert
            Assert.IsTrue(ContainsError(errors, "NarrativeId"));
        }

        [Test]
        public void EmptyNodeId_ReturnsError()
        {
            // Arrange
            MakeValidConfiguration();
            _data.Nodes[1].NodeId = string.Empty;

            // Act
            List<string> errors = _data.ValidateConfiguration();

            // Assert
            Assert.IsTrue(ContainsError(errors, "NodeId"));
        }

        [Test]
        public void DuplicateNodeId_ReturnsError()
        {
            // Arrange
            MakeValidConfiguration();
            _data.Nodes[1].NodeId = "node_start";

            // Act
            List<string> errors = _data.ValidateConfiguration();

            // Assert
            Assert.IsTrue(ContainsError(errors, "重复"));
        }

        [Test]
        public void NullNode_ReturnsError()
        {
            // Arrange
            MakeValidConfiguration();
            _data.Nodes.Add(null);

            // Act
            List<string> errors = _data.ValidateConfiguration();

            // Assert
            Assert.IsTrue(ContainsError(errors, "节点为空"));
        }

        [Test]
        public void MissingStartNode_ReturnsError()
        {
            // Arrange
            _data.NarrativeId = "test_narrative";
            _data.StartNodeId = "node_start";
            _data.Nodes.Add(new DialogueNode { NodeId = "node_dialogue" });

            // Act
            List<string> errors = _data.ValidateConfiguration();

            // Assert
            Assert.IsTrue(ContainsError(errors, "StartNode"));
        }

        [Test]
        public void StartNodeId_PointingToDialogue_ReturnsError()
        {
            // Arrange
            MakeValidConfiguration();
            _data.StartNodeId = "node_dialogue";

            // Act
            List<string> errors = _data.ValidateConfiguration();

            // Assert
            Assert.IsTrue(ContainsError(errors, "StartNodeId"));
        }

        /// <summary>
        /// 构建一个包含 Start -> Dialogue -> End 的有效叙事图配置。
        /// </summary>
        private void MakeValidConfiguration()
        {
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
                    Speaker = "守卫",
                    Text = "你来这里做什么？",
                    NextNodeId = "node_end"
                },
                new EndNode
                {
                    NodeId = "node_end",
                    EndingId = "normal_ending"
                }
            };
        }

        /// <summary>
        /// 检查错误列表中是否包含指定关键字。
        /// </summary>
        private static bool ContainsError(List<string> errors, string keyword)
        {
            return errors.Any(e => e.Contains(keyword));
        }
    }
}