using System.Collections.Generic;
using NarrativeEchoes.Editor.NarrativeGraph;
using NarrativeEchoes.Narrative;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace NarrativeEchoes.Tests
{
    /// <summary>
    /// 叙事图自动排布算法的纯逻辑测试：分层、间距、回边与真实资产覆盖。
    /// 不打开编辑器窗口，也不修改任何叙事图资产。
    /// </summary>
    public sealed class NarrativeGraphLayoutTests
    {
        private static readonly Vector2 TestNodeSize = new Vector2(280f, 150f);

        [Test]
        public void Plan_NullOrEmpty_ReturnsEmpty()
        {
            Assert.AreEqual(0, NarrativeGraphLayout.Plan(null).Count);
            Assert.AreEqual(0, NarrativeGraphLayout.Plan(new List<NarrativeNode>()).Count);
        }

        [Test]
        public void Plan_LinearChain_PlacesLayersLeftToRightWithGap()
        {
            List<NarrativeNode> nodes = new List<NarrativeNode>
            {
                new StartNode { NodeId = "start", NextNodeId = "dialogue" },
                new DialogueNode { NodeId = "dialogue", NextNodeId = "end" },
                new EndNode { NodeId = "end", EndingId = "seal" }
            };

            Dictionary<string, Vector2> plan = NarrativeGraphLayout.Plan(nodes, node => TestNodeSize);

            Assert.AreEqual(3, plan.Count);
            float step = TestNodeSize.x + NarrativeGraphLayout.HorizontalGap;
            Assert.AreEqual(0f, plan["start"].x, 0.5f);
            Assert.AreEqual(step, plan["dialogue"].x, 0.5f);
            Assert.AreEqual(step * 2f, plan["end"].x, 0.5f);
            Assert.AreEqual(plan["start"].y, plan["dialogue"].y, 0.5f);
            Assert.AreEqual(plan["dialogue"].y, plan["end"].y, 0.5f);
        }

        [Test]
        public void Plan_BranchAndMerge_StacksSameLayerWithoutOverlap()
        {
            List<NarrativeNode> nodes = new List<NarrativeNode>
            {
                new StartNode { NodeId = "start", NextNodeId = "condition" },
                new ConditionNode
                {
                    NodeId = "condition",
                    TrueNodeId = "left",
                    FalseNodeId = "right"
                },
                new DialogueNode { NodeId = "left", NextNodeId = "join" },
                new DialogueNode { NodeId = "right", NextNodeId = "join" },
                new EndNode { NodeId = "join", EndingId = "retell" }
            };

            Dictionary<string, Vector2> plan = NarrativeGraphLayout.Plan(nodes, node => TestNodeSize);

            Assert.AreEqual(plan["left"].x, plan["right"].x, 0.5f);
            float verticalStep = Mathf.Abs(plan["left"].y - plan["right"].y);
            Assert.GreaterOrEqual(verticalStep, TestNodeSize.y + NarrativeGraphLayout.VerticalGap - 0.5f);

            float horizontalStep = TestNodeSize.x + NarrativeGraphLayout.HorizontalGap;
            Assert.AreEqual(plan["condition"].x + horizontalStep, plan["left"].x, 0.5f);
            Assert.AreEqual(plan["left"].x + horizontalStep, plan["join"].x, 0.5f);

            AssertRectsDoNotOverlap(plan, nodes.Count);
        }

        [Test]
        public void Plan_ChoiceBranches_AllOptionsShareNextLayer()
        {
            ChoiceNode choice = new ChoiceNode
            {
                NodeId = "choice",
                Options = new List<ChoiceOptionData>
                {
                    new ChoiceOptionData { OptionId = "option_1", DisplayText = "封存核心", NextNodeId = "seal" },
                    new ChoiceOptionData { OptionId = "option_2", DisplayText = "重启回声", NextNodeId = "restart" },
                    new ChoiceOptionData { OptionId = "option_3", DisplayText = "共述回声", NextNodeId = "retell" }
                }
            };
            List<NarrativeNode> nodes = new List<NarrativeNode>
            {
                choice,
                new EndNode { NodeId = "seal", EndingId = "seal" },
                new EndNode { NodeId = "restart", EndingId = "restart" },
                new EndNode { NodeId = "retell", EndingId = "retell" }
            };

            Dictionary<string, Vector2> plan = NarrativeGraphLayout.Plan(nodes, node => TestNodeSize);

            float nextLayerX = TestNodeSize.x + NarrativeGraphLayout.HorizontalGap;
            Assert.AreEqual(nextLayerX, plan["seal"].x, 0.5f);
            Assert.AreEqual(nextLayerX, plan["restart"].x, 0.5f);
            Assert.AreEqual(nextLayerX, plan["retell"].x, 0.5f);
            AssertRectsDoNotOverlap(plan, nodes.Count);
        }

        [Test]
        public void Plan_CycleWithBackEdge_PlacesBackTargetBeforeJump()
        {
            List<NarrativeNode> nodes = new List<NarrativeNode>
            {
                new StartNode { NodeId = "start", NextNodeId = "core" },
                new DialogueNode { NodeId = "core", NextNodeId = "hint" },
                new JumpNode { NodeId = "hint", TargetNodeId = "core" }
            };

            Dictionary<string, Vector2> plan = NarrativeGraphLayout.Plan(nodes, node => TestNodeSize);

            Assert.AreEqual(3, plan.Count);
            Assert.Less(plan["start"].x, plan["core"].x);
            Assert.Less(plan["core"].x, plan["hint"].x);
            Assert.IsFalse(float.IsNaN(plan["hint"].x) || float.IsInfinity(plan["hint"].x));
        }

        [Test]
        public void Plan_PureCycleWithoutRoot_PlacesAllNodes()
        {
            List<NarrativeNode> nodes = new List<NarrativeNode>
            {
                new DialogueNode { NodeId = "a", NextNodeId = "b" },
                new DialogueNode { NodeId = "b", NextNodeId = "a" }
            };

            Dictionary<string, Vector2> plan = NarrativeGraphLayout.Plan(nodes, node => TestNodeSize);

            Assert.AreEqual(2, plan.Count);
            Assert.AreNotEqual(plan["a"], plan["b"]);
            AssertRectsDoNotOverlap(plan, nodes.Count);
        }

        [Test]
        public void Plan_ZeroSize_FallsBackToDefaultDimensions()
        {
            List<NarrativeNode> nodes = new List<NarrativeNode>
            {
                new StartNode { NodeId = "start", NextNodeId = "end" },
                new EndNode { NodeId = "end", EndingId = "seal" }
            };

            Dictionary<string, Vector2> plan = NarrativeGraphLayout.Plan(nodes, node => Vector2.zero);

            float expectedStep = NarrativeGraphLayout.DefaultNodeWidth + NarrativeGraphLayout.HorizontalGap;
            Assert.AreEqual(expectedStep, plan["end"].x, 0.5f);
        }

        [Test]
        public void GetTargetIds_CollectsDistinctBranchTargets()
        {
            ConditionNode condition = new ConditionNode
            {
                NodeId = "condition",
                TrueNodeId = "a",
                FalseNodeId = "b"
            };
            ChoiceNode choice = new ChoiceNode
            {
                NodeId = "choice",
                Options = new List<ChoiceOptionData>
                {
                    new ChoiceOptionData { OptionId = "option_1", NextNodeId = "a" },
                    new ChoiceOptionData { OptionId = "option_2", NextNodeId = "" },
                    new ChoiceOptionData { OptionId = "option_3", NextNodeId = "a" }
                }
            };

            CollectionAssert.AreEqual(new[] { "a", "b" }, NarrativeGraphLayout.GetTargetIds(condition));
            CollectionAssert.AreEqual(new[] { "a" }, NarrativeGraphLayout.GetTargetIds(choice));
            Assert.AreEqual(0, NarrativeGraphLayout.GetTargetIds(new EndNode { NodeId = "end" }).Count);
        }

        [TestCase("Assets/_Project/Data/Narrative/NG_Ruins_Guard.asset", 11)]
        [TestCase("Assets/_Project/Data/Narrative/NG_DuskCourt_Endings.asset", 46)]
        public void Plan_RealGraph_PlacesEveryNodeWithoutOverlap(string assetPath, int expectedNodeCount)
        {
            NarrativeGraphData data = AssetDatabase.LoadAssetAtPath<NarrativeGraphData>(assetPath);

            Assert.IsNotNull(data, "找不到叙事图资产：" + assetPath);
            Assert.AreEqual(expectedNodeCount, data.Nodes.Count);

            Dictionary<string, Vector2> plan = NarrativeGraphLayout.Plan(data.Nodes, node => TestNodeSize);

            Assert.AreEqual(expectedNodeCount, plan.Count);
            foreach (KeyValuePair<string, Vector2> entry in plan)
            {
                Assert.IsFalse(float.IsNaN(entry.Value.x) || float.IsNaN(entry.Value.y), entry.Key);
                Assert.IsFalse(float.IsInfinity(entry.Value.x) || float.IsInfinity(entry.Value.y), entry.Key);
            }

            AssertRectsDoNotOverlap(plan, expectedNodeCount);
        }

        /// <summary>
        /// 所有节点按统一测试尺寸摆放后，任意两个节点的矩形不得重叠（允许 0.5px 取整误差）。
        /// </summary>
        private static void AssertRectsDoNotOverlap(Dictionary<string, Vector2> plan, int expectedCount)
        {
            List<KeyValuePair<string, Vector2>> entries = new List<KeyValuePair<string, Vector2>>(plan);
            Assert.AreEqual(expectedCount, entries.Count);

            for (int i = 0; i < entries.Count; i++)
            {
                Rect first = new Rect(entries[i].Value, TestNodeSize);
                for (int j = i + 1; j < entries.Count; j++)
                {
                    Rect second = new Rect(entries[j].Value, TestNodeSize);
                    bool separatedX = first.xMax <= second.x + 0.5f || second.xMax <= first.x + 0.5f;
                    bool separatedY = first.yMax <= second.y + 0.5f || second.yMax <= first.y + 0.5f;
                    Assert.IsTrue(
                        separatedX || separatedY,
                        $"节点重叠：{entries[i].Key} {first} 与 {entries[j].Key} {second}");
                }
            }
        }
    }
}
