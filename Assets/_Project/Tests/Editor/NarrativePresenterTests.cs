using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using NarrativeEchoes.Character;
using NarrativeEchoes.Core;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Quest;
using UnityEngine;
using UnityEngine.TestTools;

namespace NarrativeEchoes.Narrative.Tests
{
    /// <summary>
    /// 叙事呈现器的测试：锁住运行中重复请求被忽略、失败收口只通知一次且保留 Failed 状态、
    /// 外部中止（ESC）能正确停止叙事三条边界。
    /// EditMode 下 MonoBehaviour 生命周期不会自动驱动，Awake / OnEnable / OnDisable 用反射显式调用。
    /// </summary>
    public sealed class NarrativePresenterTests
    {
        private static readonly MethodInfo AwakeMethod = GetLifecycleMethod("Awake");
        private static readonly MethodInfo EnableMethod = GetLifecycleMethod("OnEnable");
        private static readonly MethodInfo DisableMethod = GetLifecycleMethod("OnDisable");

        private readonly List<NarrativeGraphData> _createdGraphs = new List<NarrativeGraphData>();

        private GameObject _world;
        private GameObject _presenterObject;
        private NarrativePresenter _presenter;
        private CharacterStatsController _statsController;
        private CharacterStatsData _statsData;
        private InventoryManager _inventoryManager;
        private QuestManager _questManager;
        private bool _presenterEnabled;

        private int _openedCount;
        private int _closedCount;
        private int _presentedCount;
        private int _endedCount;
        private int _abortedCount;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();

            _openedCount = 0;
            _closedCount = 0;
            _presentedCount = 0;
            _endedCount = 0;
            _abortedCount = 0;

            _world = new GameObject("NarrativePresenterTests_World");
            _statsData = ScriptableObject.CreateInstance<CharacterStatsData>();
            _statsController = _world.AddComponent<CharacterStatsController>();
            SetField(_statsController, "_stats", new CharacterStats(_statsData));
            _inventoryManager = _world.AddComponent<InventoryManager>();
            _questManager = _world.AddComponent<QuestManager>();

            _presenterObject = new GameObject("NarrativePresenterTests_Presenter");
            _presenter = _presenterObject.AddComponent<NarrativePresenter>();

            EventBus.Subscribe<DialogueOpenedEvent>(OnDialogueOpened);
            EventBus.Subscribe<DialogueClosedEvent>(OnDialogueClosed);
            EventBus.Subscribe<NarrativeDialoguePresentedEvent>(OnNarrativeDialoguePresented);
            EventBus.Subscribe<NarrativeDialogueEndedEvent>(OnNarrativeDialogueEnded);
            EventBus.Subscribe<DialogueAbortedEvent>(OnDialogueAborted);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<DialogueOpenedEvent>(OnDialogueOpened);
            EventBus.Unsubscribe<DialogueClosedEvent>(OnDialogueClosed);
            EventBus.Unsubscribe<NarrativeDialoguePresentedEvent>(OnNarrativeDialoguePresented);
            EventBus.Unsubscribe<NarrativeDialogueEndedEvent>(OnNarrativeDialogueEnded);
            EventBus.Unsubscribe<DialogueAbortedEvent>(OnDialogueAborted);

            if (_presenterEnabled && _presenter != null)
            {
                DisableMethod.Invoke(_presenter, null);
            }
            _presenterEnabled = false;

            if (_presenterObject != null)
            {
                UnityEngine.Object.DestroyImmediate(_presenterObject);
            }
            if (_world != null)
            {
                UnityEngine.Object.DestroyImmediate(_world);
            }
            for (int i = 0; i < _createdGraphs.Count; i++)
            {
                if (_createdGraphs[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdGraphs[i]);
                }
            }
            _createdGraphs.Clear();
            if (_statsData != null)
            {
                UnityEngine.Object.DestroyImmediate(_statsData);
            }

            _presenter = null;
            _presenterObject = null;
            _world = null;
            _statsController = null;
            _statsData = null;
            _inventoryManager = null;
            _questManager = null;

            EventBus.ClearAll();
        }

        [Test]
        public void OnNarrativeRequested_WhileWaitingForDialogue_IgnoresSecondRequest()
        {
            NarrativeGraphData graph = CreateDialogueGraph("narrative_a", "第一句");
            InitializePresenter(graph);

            EventBus.Raise(new NarrativeRequestedEvent("narrative_a", "npc_a"));
            NarrativeExecutor firstExecutor = _presenter.Executor;
            Assert.IsNotNull(firstExecutor);
            Assert.AreEqual(NarrativeExecutionState.WaitingForDialogue, firstExecutor.State);
            Assert.AreEqual(1, _openedCount);
            Assert.AreEqual(1, _presentedCount);

            LogAssert.Expect(LogType.Warning, new Regex("当前已有叙事正在执行"));
            EventBus.Raise(new NarrativeRequestedEvent("narrative_a", "npc_a"));

            Assert.AreSame(firstExecutor, _presenter.Executor);
            Assert.AreEqual(NarrativeExecutionState.WaitingForDialogue, firstExecutor.State);
            Assert.AreEqual(1, _openedCount);
            Assert.AreEqual(1, _presentedCount);
            Assert.AreEqual(0, _endedCount);
            Assert.AreEqual(0, _abortedCount);
        }

        [Test]
        public void OnNarrativeRequested_WhileWaitingForChoice_IgnoresSecondRequest()
        {
            NarrativeGraphData firstGraph = CreateGraph(
                "narrative_a",
                new StartNode { NodeId = "start", NextNodeId = "choice" },
                new ChoiceNode
                {
                    NodeId = "choice",
                    Options = new List<ChoiceOptionData>
                    {
                        new ChoiceOptionData
                        {
                            OptionId = "opt_a",
                            DisplayText = "选项 A",
                            NextNodeId = "end"
                        }
                    }
                },
                new EndNode { NodeId = "end" });
            NarrativeGraphData secondGraph = CreateDialogueGraph("narrative_b", "第二段剧情");
            InitializePresenter(firstGraph, secondGraph);

            EventBus.Raise(new NarrativeRequestedEvent("narrative_a", "npc_a"));
            NarrativeExecutor firstExecutor = _presenter.Executor;
            Assert.IsNotNull(firstExecutor);
            Assert.AreEqual(NarrativeExecutionState.WaitingForChoice, firstExecutor.State);
            Assert.AreEqual(1, _openedCount);

            LogAssert.Expect(LogType.Warning, new Regex("当前已有叙事正在执行"));
            EventBus.Raise(new NarrativeRequestedEvent("narrative_b", "npc_b"));

            Assert.AreSame(firstExecutor, _presenter.Executor);
            Assert.AreEqual(NarrativeExecutionState.WaitingForChoice, firstExecutor.State);
            Assert.AreEqual(1, _openedCount);
            Assert.AreEqual(0, _presentedCount);
        }

        [Test]
        public void Continue_WhenActionThrows_CleansUpOnceAndKeepsFailedState()
        {
            NarrativeGraphData graph = CreateGraph(
                "narrative_a",
                new StartNode { NodeId = "start", NextNodeId = "d1" },
                new DialogueNode
                {
                    NodeId = "d1",
                    Speaker = "NPC",
                    Text = "第一句",
                    NextNodeId = "event"
                },
                new EventNode
                {
                    NodeId = "event",
                    Actions = new List<IStoryAction> { new ThrowingAction() },
                    NextNodeId = "end"
                },
                new EndNode { NodeId = "end" });
            InitializePresenter(graph);

            EventBus.Raise(new NarrativeRequestedEvent("narrative_a", "npc_a"));
            NarrativeExecutor executor = _presenter.Executor;
            Assert.IsNotNull(executor);
            Assert.AreEqual(NarrativeExecutionState.WaitingForDialogue, executor.State);
            Assert.AreEqual(1, _openedCount);
            Assert.AreEqual(1, _presentedCount);

            LogAssert.Expect(LogType.Exception, new Regex("Presenter 测试动作异常"));
            LogAssert.Expect(LogType.Warning, new Regex("叙事执行发生异常"));
            LogAssert.Expect(LogType.Error, new Regex("叙事执行失败"));

            NarrativeExecutionResult result = _presenter.Continue();

            Assert.IsFalse(result.IsSuccess);
            Assert.IsNull(_presenter.Executor);
            Assert.AreEqual(NarrativeExecutionState.Failed, executor.State);
            Assert.AreEqual(1, _endedCount);
            Assert.AreEqual(1, _abortedCount);
            Assert.AreEqual(0, _closedCount);
            Assert.AreEqual(1, _openedCount);
            Assert.AreEqual(1, _presentedCount);
        }

        [Test]
        public void DialogueAbortedEvent_WhileActive_StopsNarrativeAndNotifiesOnce()
        {
            NarrativeGraphData graph = CreateDialogueGraph("narrative_a", "第一句");
            InitializePresenter(graph);

            EventBus.Raise(new NarrativeRequestedEvent("narrative_a", "npc_a"));
            NarrativeExecutor executor = _presenter.Executor;
            Assert.IsNotNull(executor);
            Assert.AreEqual(NarrativeExecutionState.WaitingForDialogue, executor.State);

            EventBus.Raise(new DialogueAbortedEvent());

            Assert.IsNull(_presenter.Executor);
            Assert.AreEqual(NarrativeExecutionState.Cancelled, executor.State);
            Assert.AreEqual(1, _endedCount);
            Assert.AreEqual(1, _abortedCount);
            Assert.AreEqual(0, _closedCount);
        }

        [Test]
        public void Continue_ToEnd_ThenNewRequest_StartsNewNarrative()
        {
            NarrativeGraphData graph = CreateDialogueGraph("narrative_a", "第一句");
            InitializePresenter(graph);

            EventBus.Raise(new NarrativeRequestedEvent("narrative_a", "npc_a"));
            NarrativeExecutor firstExecutor = _presenter.Executor;
            Assert.IsNotNull(firstExecutor);

            NarrativeExecutionResult result = _presenter.Continue();

            Assert.IsTrue(result.IsSuccess);
            Assert.IsNull(_presenter.Executor);
            Assert.AreEqual(NarrativeExecutionState.Completed, firstExecutor.State);
            Assert.AreEqual(1, _endedCount);
            Assert.AreEqual(1, _closedCount);
            Assert.AreEqual(0, _abortedCount);

            EventBus.Raise(new NarrativeRequestedEvent("narrative_a", "npc_a"));

            Assert.IsNotNull(_presenter.Executor);
            Assert.AreNotSame(firstExecutor, _presenter.Executor);
            Assert.AreEqual(NarrativeExecutionState.WaitingForDialogue, _presenter.Executor.State);
            Assert.AreEqual(2, _openedCount);
            Assert.AreEqual(2, _presentedCount);
        }

        [Test]
        public void OnNarrativeRequested_PureAutoNarrative_CompletesWithoutUiAndIgnoresLaterAbort()
        {
            NarrativeGraphData graph = CreateGraph(
                "narrative_auto",
                new StartNode { NodeId = "start", NextNodeId = "end" },
                new EndNode { NodeId = "end" });
            InitializePresenter(graph);

            EventBus.Raise(new NarrativeRequestedEvent("narrative_auto", "npc_a"));

            // 纯自动剧情没有对话节点：完成后清掉执行器，且不应发布任何 UI 事件。
            Assert.IsNull(_presenter.Executor);
            Assert.AreEqual(0, _openedCount);
            Assert.AreEqual(0, _presentedCount);
            Assert.AreEqual(0, _endedCount);
            Assert.AreEqual(0, _closedCount);
            Assert.AreEqual(0, _abortedCount);

            // 之后的取消事件没有活跃叙事可取消，Presenter 不应再发界面关闭事件。
            EventBus.Raise(new DialogueAbortedEvent());
            Assert.IsNull(_presenter.Executor);
            Assert.AreEqual(0, _endedCount);
        }

        private void InitializePresenter(params NarrativeGraphData[] graphs)
        {
            SetField(_presenter, "_statsController", _statsController);
            SetField(_presenter, "_inventoryManager", _inventoryManager);
            SetField(_presenter, "_questManager", _questManager);
            SetField(_presenter, "_narrativeGraphs", graphs);

            AwakeMethod.Invoke(_presenter, null);
            EnableMethod.Invoke(_presenter, null);
            _presenterEnabled = true;
        }

        private NarrativeGraphData CreateDialogueGraph(string narrativeId, string text)
        {
            return CreateGraph(
                narrativeId,
                new StartNode { NodeId = "start", NextNodeId = "d1" },
                new DialogueNode
                {
                    NodeId = "d1",
                    Speaker = "NPC",
                    Text = text,
                    NextNodeId = "end"
                },
                new EndNode { NodeId = "end" });
        }

        private NarrativeGraphData CreateGraph(string narrativeId, params NarrativeNode[] nodes)
        {
            NarrativeGraphData graph = ScriptableObject.CreateInstance<NarrativeGraphData>();
            graph.name = narrativeId;
            graph.NarrativeId = narrativeId;
            graph.StartNodeId = "start";
            graph.Nodes = new List<NarrativeNode>(nodes);
            _createdGraphs.Add(graph);
            return graph;
        }

        private void OnDialogueOpened(DialogueOpenedEvent evt)
        {
            _openedCount++;
        }

        private void OnDialogueClosed(DialogueClosedEvent evt)
        {
            _closedCount++;
        }

        private void OnNarrativeDialoguePresented(NarrativeDialoguePresentedEvent evt)
        {
            _presentedCount++;
        }

        private void OnNarrativeDialogueEnded(NarrativeDialogueEndedEvent evt)
        {
            _endedCount++;
        }

        private void OnDialogueAborted(DialogueAbortedEvent evt)
        {
            _abortedCount++;
        }

        private static MethodInfo GetLifecycleMethod(string name)
        {
            MethodInfo method = typeof(NarrativePresenter).GetMethod(
                name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"NarrativePresenter 缺少生命周期方法 {name}");
            return method;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"{target.GetType().Name} 缺少字段 {fieldName}");
            field.SetValue(target, value);
        }

        private sealed class ThrowingAction : IStoryAction
        {
            public void Execute(GameContext context)
            {
                throw new System.InvalidOperationException("Presenter 测试动作异常");
            }
        }
    }
}
