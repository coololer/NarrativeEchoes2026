using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NarrativeEchoes.Editor.NarrativeGraph;
using NarrativeEchoes.Editor.Presentation;
using NarrativeEchoes.Inventory;
using NUnit.Framework;
using NarrativeEchoes.Character;
using NarrativeEchoes.Core;
using NarrativeEchoes.Narrative;
using NarrativeEchoes.Quest;
using NarrativeEchoes.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace NarrativeEchoes.Tests
{
    /// <summary>
    /// 暮色回声庭终局叙事测试：结局 ID 记录与事件广播、
    /// 三结局剧情图与四份证词图的结构校验、以及真实图资产上的条件分支。
    /// </summary>
    public sealed class DuskCourtNarrativeTests
    {
        private const string NarrativeFolder = "Assets/_Project/Data/Narrative";
        private const string GuardPath = NarrativeFolder + "/NG_Ruins_Guard.asset";
        private const string EndingsPath =
            NarrativeFolder + "/NG_DuskCourt_Endings.asset";
        private const string YanPath =
            NarrativeFolder + "/NG_DuskCourt_Testimony_Yan.asset";
        private const string ZhuoPath =
            NarrativeFolder + "/NG_DuskCourt_Testimony_Zhuo.asset";
        private const string LanPath =
            NarrativeFolder + "/NG_DuskCourt_Testimony_Lan.asset";
        private const string YaPath =
            NarrativeFolder + "/NG_DuskCourt_Testimony_Ya.asset";

        private static readonly MethodInfo AwakeMethod =
            typeof(NarrativePresenter).GetMethod(
                "Awake", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo EnableMethod =
            typeof(NarrativePresenter).GetMethod(
                "OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo DisableMethod =
            typeof(NarrativePresenter).GetMethod(
                "OnDisable", BindingFlags.Instance | BindingFlags.NonPublic);

        private readonly List<NarrativeGraphData> _createdGraphs =
            new List<NarrativeGraphData>();
        private readonly List<ItemData> _createdItems = new List<ItemData>();

        private GameObject _world;
        private GameObject _presenterObject;
        private NarrativePresenter _presenter;
        private CharacterStatsController _statsController;
        private CharacterStatsData _statsData;
        private InventoryManager _inventoryManager;
        private QuestManager _questManager;
        private bool _presenterEnabled;

        private GameObject _inventoryObject;

        private int _openedCount;
        private int _closedCount;
        private int _endedCount;
        private int _endingCount;
        private string _lastEndingId = string.Empty;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();

            _openedCount = 0;
            _closedCount = 0;
            _endedCount = 0;
            _endingCount = 0;
            _lastEndingId = string.Empty;

            EventBus.Subscribe<DialogueOpenedEvent>(OnDialogueOpened);
            EventBus.Subscribe<DialogueClosedEvent>(OnDialogueClosed);
            EventBus.Subscribe<NarrativeDialogueEndedEvent>(OnNarrativeEnded);
            EventBus.Subscribe<EndingReachedEvent>(OnEndingReached);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<DialogueOpenedEvent>(OnDialogueOpened);
            EventBus.Unsubscribe<DialogueClosedEvent>(OnDialogueClosed);
            EventBus.Unsubscribe<NarrativeDialogueEndedEvent>(OnNarrativeEnded);
            EventBus.Unsubscribe<EndingReachedEvent>(OnEndingReached);

            DestroyPresenter();
            DestroyInventory();

            foreach (NarrativeGraphData graph in _createdGraphs)
            {
                if (graph != null)
                {
                    Object.DestroyImmediate(graph);
                }
            }
            _createdGraphs.Clear();

            foreach (ItemData item in _createdItems)
            {
                if (item != null)
                {
                    Object.DestroyImmediate(item);
                }
            }
            _createdItems.Clear();

            EventBus.ClearAll();
        }

        // =====================================================
        // 一、执行器：结局 ID 记录与清空
        // =====================================================

        [Test]
        public void Executor_EndNodeWithEndingId_RecordsEndingId()
        {
            NarrativeExecutor executor =
                new NarrativeExecutor(new GameContext(null, null, null));
            NarrativeGraphData graph = CreateGraph(
                new StartNode { NodeId = "start", NextNodeId = "d1" },
                new DialogueNode
                {
                    NodeId = "d1",
                    Speaker = "回响核心",
                    Text = "最后一句",
                    NextNodeId = "end"
                },
                new EndNode
                {
                    NodeId = "end",
                    EndingId = DuskCourtEndingPalette.SealEndingId
                });

            executor.StartNarrative(graph);

            Assert.AreEqual(NarrativeExecutionState.WaitingForDialogue, executor.State);
            Assert.AreEqual(string.Empty, executor.ReachedEndingId);

            executor.Continue();

            Assert.AreEqual(NarrativeExecutionState.Completed, executor.State);
            Assert.AreEqual(DuskCourtEndingPalette.SealEndingId, executor.ReachedEndingId);
        }

        [Test]
        public void Executor_RestartAndStop_ClearReachedEndingId()
        {
            NarrativeExecutor executor =
                new NarrativeExecutor(new GameContext(null, null, null));
            NarrativeGraphData endingGraph = CreateGraph(
                new StartNode { NodeId = "start", NextNodeId = "end" },
                new EndNode
                {
                    NodeId = "end",
                    EndingId = DuskCourtEndingPalette.SealEndingId
                });
            NarrativeGraphData dialogueGraph = CreateGraph(
                new StartNode { NodeId = "start", NextNodeId = "d1" },
                new DialogueNode
                {
                    NodeId = "d1",
                    Text = "等待",
                    NextNodeId = "end"
                },
                new EndNode { NodeId = "end" });

            executor.StartNarrative(endingGraph);
            Assert.AreEqual(DuskCourtEndingPalette.SealEndingId, executor.ReachedEndingId);

            executor.StopNarrative();
            Assert.AreEqual(string.Empty, executor.ReachedEndingId);

            executor.StartNarrative(dialogueGraph);
            Assert.AreEqual(NarrativeExecutionState.WaitingForDialogue, executor.State);
            Assert.AreEqual(string.Empty, executor.ReachedEndingId);

            executor.Continue();
            Assert.AreEqual(NarrativeExecutionState.Completed, executor.State);
            Assert.AreEqual(string.Empty, executor.ReachedEndingId);

            // 上一次留下了结局 ID，下一次开始新叙事时必须清空
            executor.StartNarrative(endingGraph);
            Assert.AreEqual(DuskCourtEndingPalette.SealEndingId, executor.ReachedEndingId);
            executor.StartNarrative(dialogueGraph);
            Assert.AreEqual(string.Empty, executor.ReachedEndingId);
        }

        [Test]
        public void Executor_FailedStart_ClearsReachedEndingId()
        {
            NarrativeExecutor executor =
                new NarrativeExecutor(new GameContext(null, null, null));
            NarrativeGraphData endingGraph = CreateGraph(
                new StartNode { NodeId = "start", NextNodeId = "end" },
                new EndNode
                {
                    NodeId = "end",
                    EndingId = DuskCourtEndingPalette.RestartEndingId
                });
            NarrativeGraphData brokenGraph = CreateGraph(
                new EndNode { NodeId = "end" });
            brokenGraph.StartNodeId = "missing";

            executor.StartNarrative(endingGraph);
            Assert.AreEqual(DuskCourtEndingPalette.RestartEndingId, executor.ReachedEndingId);

            LogAssert.Expect(
                LogType.Warning,
                new Regex("找不到有效的 Start 节点"));
            NarrativeExecutionResult result = executor.StartNarrative(brokenGraph);

            Assert.IsFalse(result.IsSuccess);
            Assert.AreEqual(NarrativeExecutionState.Failed, executor.State);
            Assert.AreEqual(string.Empty, executor.ReachedEndingId);
        }

        // =====================================================
        // 二、Presenter：EndingReachedEvent 广播
        // =====================================================

        [Test]
        public void Presenter_ReachingEnding_RaisesEndingReachedEventOnce()
        {
            NarrativeGraphData graph = CreateGraph(
                new StartNode { NodeId = "start", NextNodeId = "d1" },
                new DialogueNode
                {
                    NodeId = "d1",
                    Speaker = "回响核心",
                    Text = "共述",
                    NextNodeId = "end"
                },
                new EndNode
                {
                    NodeId = "end",
                    EndingId = DuskCourtEndingPalette.RetellEndingId
                });
            InitializePresenter(graph);

            EventBus.Raise(new NarrativeRequestedEvent("test_narrative", "dusk_core"));
            Assert.AreEqual(1, _openedCount);
            Assert.AreEqual(0, _endingCount);

            NarrativeExecutionResult result = _presenter.Continue();

            Assert.IsTrue(result.IsSuccess);
            Assert.IsNull(_presenter.Executor);
            Assert.AreEqual(1, _closedCount);
            Assert.AreEqual(1, _endedCount);
            Assert.AreEqual(1, _endingCount);
            Assert.AreEqual(DuskCourtEndingPalette.RetellEndingId, _lastEndingId);
        }

        [Test]
        public void Presenter_AutoEndingWithoutDialogue_StillRaisesEndingReachedEvent()
        {
            NarrativeGraphData graph = CreateGraph(
                new StartNode { NodeId = "start", NextNodeId = "end" },
                new EndNode
                {
                    NodeId = "end",
                    EndingId = DuskCourtEndingPalette.SealEndingId
                });
            InitializePresenter(graph);

            EventBus.Raise(new NarrativeRequestedEvent("test_narrative", "dusk_core"));

            // 没有对话节点时不发任何界面事件，但结局事件仍须广播。
            Assert.IsNull(_presenter.Executor);
            Assert.AreEqual(0, _openedCount);
            Assert.AreEqual(0, _closedCount);
            Assert.AreEqual(0, _endedCount);
            Assert.AreEqual(1, _endingCount);
            Assert.AreEqual(DuskCourtEndingPalette.SealEndingId, _lastEndingId);
        }

        [Test]
        public void Presenter_EndWithoutEndingId_DoesNotRaiseEndingReachedEvent()
        {
            NarrativeGraphData graph = CreateGraph(
                new StartNode { NodeId = "start", NextNodeId = "d1" },
                new DialogueNode
                {
                    NodeId = "d1",
                    Speaker = "回响核心",
                    Text = "没有结局",
                    NextNodeId = "end"
                },
                new EndNode { NodeId = "end", EndingId = string.Empty });
            InitializePresenter(graph);

            EventBus.Raise(new NarrativeRequestedEvent("test_narrative", "dusk_core"));
            _presenter.Continue();

            Assert.AreEqual(1, _closedCount);
            Assert.AreEqual(0, _endingCount);
        }

        // =====================================================
        // 三、真实叙事图资产结构与校验
        // =====================================================

        [Test]
        public void GraphAssets_PassValidatorWithoutIssues()
        {
            string[] paths =
            {
                GuardPath,
                EndingsPath,
                YanPath,
                ZhuoPath,
                LanPath,
                YaPath
            };

            for (int i = 0; i < paths.Length; i++)
            {
                NarrativeGraphData graph = LoadGraph(paths[i]);
                List<NarrativeGraphValidator.Issue> issues =
                    NarrativeGraphValidator.Validate(graph);

                Assert.AreEqual(
                    0,
                    issues.Count,
                    paths[i] + " 校验未通过：\n"
                        + string.Join(
                            "\n",
                            issues.ConvertAll(issue =>
                                issue.Level + " " + issue.NodeId + " " + issue.Message)));
            }
        }

        [Test]
        public void EndingsGraph_DeclaresThreeEndingsFourOptionsAndAllGates()
        {
            NarrativeGraphData graph = LoadGraph(EndingsPath);

            Assert.AreEqual(DuskCourtNarrativeBuilder.EndingsNarrativeId, graph.NarrativeId);
            AssertEndingNode(graph, "end_seal", DuskCourtEndingPalette.SealEndingId);
            AssertEndingNode(graph, "end_restart", DuskCourtEndingPalette.RestartEndingId);
            AssertEndingNode(graph, "end_retell", DuskCourtEndingPalette.RetellEndingId);

            Assert.IsTrue(graph.TryGetNode("choice_endings", out NarrativeNode choiceNode));
            ChoiceNode choice = choiceNode as ChoiceNode;
            Assert.IsNotNull(choice);
            CollectionAssert.AreEquivalent(
                new[] { "option_seal", "option_restart", "option_retell", "option_leave" },
                choice.Options.ConvertAll(option => option.OptionId));

            int endingCount = 0;
            bool hasKeyGate = false;
            bool hasLogGate = false;
            HashSet<string> variableKeys = new HashSet<string>();

            foreach (NarrativeNode node in graph.Nodes)
            {
                if (node is EndNode end && !string.IsNullOrEmpty(end.EndingId))
                {
                    endingCount++;
                }

                if (node is ConditionNode condition)
                {
                    if (condition.Condition is HasItemCondition item)
                    {
                        if (item.ItemId == DuskCourtNarrativeBuilder.KeysItemId
                            && item.Amount == 3)
                        {
                            hasKeyGate = true;
                        }

                        if (item.ItemId == DuskCourtNarrativeBuilder.LogItemId
                            && item.Amount == 1)
                        {
                            hasLogGate = true;
                        }
                    }
                    else if (condition.Condition is StoryVariableCondition variable)
                    {
                        variableKeys.Add(variable.VariableKey);
                    }
                    else
                    {
                        Assert.Fail("出现了预期之外的条件类型：" + node.NodeId);
                    }
                }
            }

            Assert.AreEqual(3, endingCount);
            Assert.IsTrue(hasKeyGate, "缺少古旧钥匙门槛");
            Assert.IsTrue(hasLogGate, "缺少加密日志门槛");
            CollectionAssert.AreEquivalent(
                new[]
                {
                    DuskCourtNarrativeBuilder.TestimonyYanVariable,
                    DuskCourtNarrativeBuilder.TestimonyZhuoVariable,
                    DuskCourtNarrativeBuilder.TestimonyLanVariable,
                    DuskCourtNarrativeBuilder.TestimonyYaVariable
                },
                variableKeys);
        }

        [Test]
        public void TestimonyGraphs_SetTheirOwnStoryVariableOnly()
        {
            AssertTestimonyGraph(
                YanPath,
                DuskCourtNarrativeBuilder.TestimonyYanNarrativeId,
                DuskCourtNarrativeBuilder.TestimonyYanVariable,
                false);
            AssertTestimonyGraph(
                ZhuoPath,
                DuskCourtNarrativeBuilder.TestimonyZhuoNarrativeId,
                DuskCourtNarrativeBuilder.TestimonyZhuoVariable,
                false);
            AssertTestimonyGraph(
                LanPath,
                DuskCourtNarrativeBuilder.TestimonyLanNarrativeId,
                DuskCourtNarrativeBuilder.TestimonyLanVariable,
                true);
            AssertTestimonyGraph(
                YaPath,
                DuskCourtNarrativeBuilder.TestimonyYaNarrativeId,
                DuskCourtNarrativeBuilder.TestimonyYaVariable,
                false);
        }

        [Test]
        public void GuardOpening_IsYanOpeningWithEmptyEndingIds()
        {
            NarrativeGraphData graph = LoadGraph(GuardPath);

            Assert.IsTrue(graph.TryGetNode("node_dialogue", out NarrativeNode node));
            DialogueNode dialogue = node as DialogueNode;
            Assert.IsNotNull(dialogue);
            Assert.AreEqual("守门者·砚", dialogue.Speaker);

            Assert.IsTrue(graph.TryGetNode("end_a", out NarrativeNode endA));
            Assert.IsTrue(graph.TryGetNode("end_b", out NarrativeNode endB));
            Assert.AreEqual(string.Empty, ((EndNode)endA).EndingId);
            Assert.AreEqual(string.Empty, ((EndNode)endB).EndingId);
        }

        // =====================================================
        // 四、真实图资产上的条件分支
        // =====================================================

        [Test]
        public void EndingsFlow_WithoutKeys_ShowsLockedIntro()
        {
            NarrativeGraphData graph = LoadGraph(EndingsPath);
            InventoryManager inventory = CreateTestInventory();
            NarrativeExecutor executor =
                new NarrativeExecutor(new GameContext(null, inventory, null));

            NarrativeExecutionResult result = executor.StartNarrative(graph);

            Assert.IsTrue(result.IsSuccess);
            Assert.AreEqual(NarrativeExecutionState.WaitingForDialogue, executor.State);
            Assert.AreEqual("intro_locked", executor.CurrentNodeId);

            executor.Continue();

            Assert.AreEqual(NarrativeExecutionState.Completed, executor.State);
            Assert.AreEqual(string.Empty, executor.ReachedEndingId);
        }

        [Test]
        public void EndingsFlow_WithThreeKeys_SealAndRestart_ReachTheirEndings()
        {
            NarrativeGraphData graph = LoadGraph(EndingsPath);
            InventoryManager inventory = CreateTestInventory();
            Assert.AreEqual(3, inventory.AddItem(DuskCourtNarrativeBuilder.KeysItemId, 3));
            NarrativeExecutor executor =
                new NarrativeExecutor(new GameContext(null, inventory, null));

            executor.StartNarrative(graph);
            Assert.AreEqual("core_intro", executor.CurrentNodeId);
            executor.Continue();
            Assert.AreEqual(NarrativeExecutionState.WaitingForChoice, executor.State);
            Assert.AreEqual("choice_endings", executor.CurrentNodeId);

            executor.SelectChoice("option_seal");
            Assert.AreEqual("dialogue_seal", executor.CurrentNodeId);
            executor.Continue();
            Assert.AreEqual(NarrativeExecutionState.Completed, executor.State);
            Assert.AreEqual(DuskCourtEndingPalette.SealEndingId, executor.ReachedEndingId);

            executor.StartNarrative(graph);
            executor.Continue();
            executor.SelectChoice("option_restart");
            Assert.AreEqual("dialogue_restart", executor.CurrentNodeId);
            executor.Continue();
            Assert.AreEqual(NarrativeExecutionState.Completed, executor.State);
            Assert.AreEqual(DuskCourtEndingPalette.RestartEndingId, executor.ReachedEndingId);

            // 离开分支不产生结局，也不清掉已有背包物品
            executor.StartNarrative(graph);
            executor.Continue();
            executor.SelectChoice("option_leave");
            executor.Continue();
            Assert.AreEqual(NarrativeExecutionState.Completed, executor.State);
            Assert.AreEqual(string.Empty, executor.ReachedEndingId);
            Assert.AreEqual(3, inventory.GetItemCount(DuskCourtNarrativeBuilder.KeysItemId));
        }

        [Test]
        public void EndingsFlow_Retell_ExplainsEachMissingRequirement()
        {
            NarrativeGraphData graph = LoadGraph(EndingsPath);
            InventoryManager inventory = CreateTestInventory();
            Assert.AreEqual(3, inventory.AddItem(DuskCourtNarrativeBuilder.KeysItemId, 3));
            GameContext context = new GameContext(null, inventory, null);
            NarrativeExecutor executor = new NarrativeExecutor(context);

            executor.StartNarrative(graph);
            executor.Continue();

            // 缺加密日志
            executor.SelectChoice("option_retell");
            Assert.AreEqual("hint_retell_log", executor.CurrentNodeId);
            executor.Continue();
            Assert.AreEqual(NarrativeExecutionState.WaitingForChoice, executor.State);
            Assert.AreEqual("choice_endings", executor.CurrentNodeId);

            // 有日志但没有证词：旧档缺变量按未完成处理
            Assert.AreEqual(1, inventory.AddItem(DuskCourtNarrativeBuilder.LogItemId, 1));
            executor.SelectChoice("option_retell");
            Assert.AreEqual("hint_retell_yan", executor.CurrentNodeId);
            executor.Continue();

            context.SetStoryVariable(
                DuskCourtNarrativeBuilder.TestimonyYanVariable, 1);
            executor.SelectChoice("option_retell");
            Assert.AreEqual("hint_retell_zhuo", executor.CurrentNodeId);
            executor.Continue();

            context.SetStoryVariable(
                DuskCourtNarrativeBuilder.TestimonyZhuoVariable, 1);
            executor.SelectChoice("option_retell");
            Assert.AreEqual("hint_retell_lan", executor.CurrentNodeId);
            executor.Continue();

            context.SetStoryVariable(
                DuskCourtNarrativeBuilder.TestimonyLanVariable, 1);
            executor.SelectChoice("option_retell");
            Assert.AreEqual("hint_retell_ya", executor.CurrentNodeId);
            executor.Continue();

            context.SetStoryVariable(
                DuskCourtNarrativeBuilder.TestimonyYaVariable, 1);
            executor.SelectChoice("option_retell");
            Assert.AreEqual("dialogue_retell", executor.CurrentNodeId);
            executor.Continue();

            Assert.AreEqual(NarrativeExecutionState.Completed, executor.State);
            Assert.AreEqual(DuskCourtEndingPalette.RetellEndingId, executor.ReachedEndingId);
        }

        [Test]
        public void TestimonyGraphs_SetVariableOnlyWhenUnlocked()
        {
            InventoryManager inventory = CreateTestInventory();
            GameContext context = new GameContext(null, inventory, null);
            NarrativeExecutor executor = new NarrativeExecutor(context);

            NarrativeExecutionResult yanResult =
                executor.StartNarrative(LoadGraph(YanPath));
            Assert.IsTrue(yanResult.IsSuccess);
            Assert.AreEqual(NarrativeExecutionState.WaitingForDialogue, executor.State);
            Assert.IsTrue(context.TryGetStoryVariable(
                DuskCourtNarrativeBuilder.TestimonyYanVariable, out int yanValue));
            Assert.AreEqual(1, yanValue);
            executor.Continue();
            Assert.AreEqual(NarrativeExecutionState.Completed, executor.State);
            Assert.AreEqual(string.Empty, executor.ReachedEndingId);

            // 没有加密日志时，澜只留下一句拒绝的话，不写变量
            executor.StartNarrative(LoadGraph(LanPath));
            Assert.AreEqual("dialogue_locked", executor.CurrentNodeId);
            Assert.IsFalse(context.TryGetStoryVariable(
                DuskCourtNarrativeBuilder.TestimonyLanVariable, out _));
            executor.Continue();
            Assert.AreEqual(NarrativeExecutionState.Completed, executor.State);

            Assert.AreEqual(1, inventory.AddItem(DuskCourtNarrativeBuilder.LogItemId, 1));
            executor.StartNarrative(LoadGraph(LanPath));
            Assert.AreEqual("dialogue_testimony", executor.CurrentNodeId);
            Assert.IsTrue(context.TryGetStoryVariable(
                DuskCourtNarrativeBuilder.TestimonyLanVariable, out int lanValue));
            Assert.AreEqual(1, lanValue);
        }

        // =====================================================
        // 辅助方法
        // =====================================================

        private static NarrativeGraphData LoadGraph(string path)
        {
            NarrativeGraphData graph =
                AssetDatabase.LoadAssetAtPath<NarrativeGraphData>(path);
            Assert.IsNotNull(graph, "缺少叙事图资产：" + path);
            return graph;
        }

        private static void AssertEndingNode(
            NarrativeGraphData graph,
            string nodeId,
            string expectedEndingId)
        {
            Assert.IsTrue(graph.TryGetNode(nodeId, out NarrativeNode node), "缺少节点：" + nodeId);
            EndNode end = node as EndNode;
            Assert.IsNotNull(end, nodeId + " 不是 End 节点");
            Assert.AreEqual(expectedEndingId, end.EndingId);
        }

        private static void AssertTestimonyGraph(
            string path,
            string narrativeId,
            string variableKey,
            bool requiresLog)
        {
            NarrativeGraphData graph = LoadGraph(path);
            Assert.AreEqual(narrativeId, graph.NarrativeId, path + " 的 NarrativeId 不符");

            bool foundAction = false;
            bool foundLogGate = false;

            foreach (NarrativeNode node in graph.Nodes)
            {
                if (node is EventNode eventNode && eventNode.Actions != null)
                {
                    foreach (IStoryAction action in eventNode.Actions)
                    {
                        if (action is SetStoryVariableAction set
                            && set.VariableKey == variableKey
                            && set.Value == 1)
                        {
                            foundAction = true;
                        }
                    }
                }

                if (node is ConditionNode condition
                    && condition.Condition is HasItemCondition item
                    && item.ItemId == DuskCourtNarrativeBuilder.LogItemId)
                {
                    foundLogGate = true;
                }

                if (node is EndNode end)
                {
                    Assert.AreEqual(
                        string.Empty,
                        end.EndingId,
                        path + " 的证词图不应声明结局");
                }
            }

            Assert.IsTrue(foundAction, path + " 未设置剧情变量 " + variableKey);
            Assert.AreEqual(requiresLog, foundLogGate, path + " 的日志门槛配置不符");
        }

        private NarrativeGraphData CreateGraph(params NarrativeNode[] nodes)
        {
            NarrativeGraphData graph =
                ScriptableObject.CreateInstance<NarrativeGraphData>();
            graph.NarrativeId = "test_narrative";
            graph.StartNodeId = "start";
            graph.Nodes = new List<NarrativeNode>(nodes);
            _createdGraphs.Add(graph);
            return graph;
        }

        private void InitializePresenter(params NarrativeGraphData[] graphs)
        {
            _world = new GameObject("DuskCourtNarrativeTests_World");
            _statsData = ScriptableObject.CreateInstance<CharacterStatsData>();
            _statsController = _world.AddComponent<CharacterStatsController>();
            SetField(_statsController, "_stats", new CharacterStats(_statsData));
            _inventoryManager = _world.AddComponent<InventoryManager>();
            _questManager = _world.AddComponent<QuestManager>();

            _presenterObject = new GameObject("DuskCourtNarrativeTests_Presenter");
            _presenter = _presenterObject.AddComponent<NarrativePresenter>();

            SetField(_presenter, "_statsController", _statsController);
            SetField(_presenter, "_inventoryManager", _inventoryManager);
            SetField(_presenter, "_questManager", _questManager);
            SetField(_presenter, "_narrativeGraphs", graphs);

            AwakeMethod.Invoke(_presenter, null);
            EnableMethod.Invoke(_presenter, null);
            _presenterEnabled = true;
        }

        private void DestroyPresenter()
        {
            if (_presenterEnabled && _presenter != null)
            {
                DisableMethod.Invoke(_presenter, null);
            }
            _presenterEnabled = false;

            if (_presenterObject != null)
            {
                Object.DestroyImmediate(_presenterObject);
            }
            if (_world != null)
            {
                Object.DestroyImmediate(_world);
            }
            if (_statsData != null)
            {
                Object.DestroyImmediate(_statsData);
            }

            _presenter = null;
            _presenterObject = null;
            _world = null;
            _statsController = null;
            _statsData = null;
            _inventoryManager = null;
            _questManager = null;
        }

        private InventoryManager CreateTestInventory()
        {
            _inventoryObject = new GameObject("DuskCourtNarrativeTests_Inventory");
            _inventoryObject.SetActive(false);

            InventoryManager manager =
                _inventoryObject.AddComponent<InventoryManager>();
            SerializedObject serialized = new SerializedObject(manager);
            SerializedProperty catalog = serialized.FindProperty("_itemCatalog");
            catalog.arraySize = 2;
            catalog.GetArrayElementAtIndex(0).objectReferenceValue =
                CreateItem(DuskCourtNarrativeBuilder.KeysItemId, 99);
            catalog.GetArrayElementAtIndex(1).objectReferenceValue =
                CreateItem(DuskCourtNarrativeBuilder.LogItemId, 1);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            _inventoryObject.SetActive(true);
            return manager;
        }

        private void DestroyInventory()
        {
            if (_inventoryObject != null)
            {
                Object.DestroyImmediate(_inventoryObject);
            }
            _inventoryObject = null;
        }

        private ItemData CreateItem(string itemId, int maxStack)
        {
            ItemData item = ScriptableObject.CreateInstance<ItemData>();
            SerializedObject serialized = new SerializedObject(item);
            serialized.FindProperty("_itemId").stringValue = itemId;
            serialized.FindProperty("_maxStack").intValue = maxStack;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            _createdItems.Add(item);
            return item;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, target.GetType().Name + " 缺少字段 " + fieldName);
            field.SetValue(target, value);
        }

        private void OnDialogueOpened(DialogueOpenedEvent evt)
        {
            _openedCount++;
        }

        private void OnDialogueClosed(DialogueClosedEvent evt)
        {
            _closedCount++;
        }

        private void OnNarrativeEnded(NarrativeDialogueEndedEvent evt)
        {
            _endedCount++;
        }

        private void OnEndingReached(EndingReachedEvent evt)
        {
            _endingCount++;
            _lastEndingId = evt.EndingId;
        }
    }
}
