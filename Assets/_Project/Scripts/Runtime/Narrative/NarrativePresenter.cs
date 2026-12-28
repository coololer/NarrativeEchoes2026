using System.Collections.Generic;
using NarrativeEchoes.Character;
using NarrativeEchoes.Core;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Quest;
using UnityEngine;

namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 叙事系统与场景中现有游戏系统之间的连接层。
    /// 不负责 UI 展示，也不复制角色、背包或任务状态。
    /// </summary>
    public sealed class NarrativePresenter : MonoBehaviour
    {
        [Header("现有游戏系统")]
        [SerializeField] private CharacterStatsController _statsController;
        [SerializeField] private InventoryManager _inventoryManager;
        [SerializeField] private QuestManager _questManager;

        [Header("叙事图配置")]
        [SerializeField] private NarrativeGraphData[] _narrativeGraphs;

        private readonly Dictionary<string, NarrativeGraphData> _graphLookup = new Dictionary<string, NarrativeGraphData>();

        private NarrativeExecutor _executor;
        private string _activeNpcId = string.Empty;
        private bool _dialogueOpened;

        private GameContext _gameContext;
        //当前游戏共享的叙事上下文 供存档系统读取与恢复
        public GameContext Context => _gameContext;
        //当前是否正在执行叙事
        public bool IsNarrativeActive => HasActiveNarrative();
        /// <summary>当前叙事执行器，供后续 UI 层读取状态。</summary>
        public NarrativeExecutor Executor => _executor;

        /// <summary>当前等待显示的对话节点。</summary>
        public DialogueNode CurrentDialogue => _executor != null ? _executor.CurrentDialogue : null;

        /// <summary>当前等待玩家选择的节点。</summary>
        public ChoiceNode CurrentChoice => _executor != null ? _executor.CurrentChoice : null;

        private void Awake()
        {
            BuildGraphLookup();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<NarrativeRequestedEvent>(OnNarrativeRequested);
            EventBus.Subscribe<NarrativeContinueRequestedEvent>(OnNarrativeContinueRequested);
            EventBus.Subscribe<NarrativeChoiceSelectedEvent>(OnNarrativeChoiceSeleted);
            EventBus.Subscribe<DialogueAbortedEvent>(OnDialogueAborted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<NarrativeRequestedEvent>(OnNarrativeRequested);
            EventBus.Unsubscribe<NarrativeContinueRequestedEvent>(OnNarrativeContinueRequested);
            EventBus.Unsubscribe<NarrativeChoiceSelectedEvent>(OnNarrativeChoiceSeleted);
            EventBus.Unsubscribe<DialogueAbortedEvent>(OnDialogueAborted);
            bool shouldNotify = _executor != null && _dialogueOpened;
            if (shouldNotify)
            {
                _executor.StopNarrative();
            }
            _dialogueOpened = false;
            _activeNpcId = string.Empty;
            _executor = null;

            if (shouldNotify)
            {
                //通知UI关闭叙事对话框
                EventBus.Raise(new NarrativeDialogueEndedEvent());
                //通知玩家控制和交互检测系统恢复 不能发布DialogueClosedEvent
                EventBus.Raise(new DialogueAbortedEvent());
            }
        }

        /// <summary>
        /// 建立 NarrativeId 到叙事图资产的查询表。
        /// </summary>
        private void BuildGraphLookup()
        {
            _graphLookup.Clear();

            if (_narrativeGraphs == null)
            {
                Debug.LogWarning("[NarrativePresenter] 尚未配置叙事图列表。", this);
                return;
            }

            foreach (NarrativeGraphData graph in _narrativeGraphs)
            {
                if (graph == null)
                {
                    Debug.LogWarning("[NarrativePresenter] 叙事图列表包含空引用。", this);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(graph.NarrativeId))
                {
                    Debug.LogWarning($"[NarrativePresenter] 叙事图 {graph.name} 的 NarrativeId 为空。", graph);
                    continue;
                }

                if (_graphLookup.ContainsKey(graph.NarrativeId))
                {
                    Debug.LogWarning($"[NarrativePresenter] NarrativeId 重复：{graph.NarrativeId}", graph);
                    continue;
                }

                _graphLookup.Add(graph.NarrativeId, graph);
            }
        }

        /// <summary>
        /// NPC 请求启动叙事时，查找叙事图并创建运行时上下文。
        /// </summary>
        private void OnNarrativeRequested(NarrativeRequestedEvent evt)
        {
            if (HasActiveNarrative())
            {
                Debug.LogWarning($"[NarrativePresenter] 当前已有叙事正在执行，忽略新的叙事请求：{evt.NarrativeId}", this);
                return;
            }

            if (string.IsNullOrWhiteSpace(evt.NarrativeId))
            {
                Debug.LogWarning("[NarrativePresenter] NarrativeId 不能为空。", this);
                return;
            }

            if (!_graphLookup.TryGetValue(evt.NarrativeId, out NarrativeGraphData graph))
            {
                Debug.LogWarning($"[NarrativePresenter] 找不到叙事图：{evt.NarrativeId}", this);
                return;
            }

            if (_statsController == null || _inventoryManager == null || _questManager == null)
            {
                Debug.LogError("[NarrativePresenter] 请在 Inspector 配置属性、背包和任务管理器。", this);
                return;
            }
            GameContext context = GetOrCreateGameContext();
            if (context == null) return;
            _executor = new NarrativeExecutor(context);
            _activeNpcId = evt.NpcId ?? string.Empty;
            _dialogueOpened = false;

            NarrativeExecutionResult result = _executor.StartNarrative(graph);

            if (!result.IsSuccess)
            {
                HandleExecutionFailure(result.Message);
                return;
            }

            OpenDialogueIfNeeded();
            PresentCurrentDialogueIfNeeded();
            PresentCurrentChoiceIfNeeded();
            CompleteDialogueIfNeeded();
        }

        /// <summary>
        /// 收到UI的继续请求后 推进当前叙事
        /// </summary>
        private void OnNarrativeContinueRequested(NarrativeContinueRequestedEvent evt)
        {
            NarrativeExecutionResult result = Continue();
            if (!result.IsSuccess)
            {
                Debug.LogWarning($"[NarrativePresenter] 推进叙事失败：{result.Message}", this);
            }
        }
        /// <summary>
        /// 将当前对话推进到下一个节点。
        /// </summary>
        public NarrativeExecutionResult Continue()
        {
            if (_executor == null)
            {
                return NarrativeExecutionResult.Failure("当前没有正在执行的叙事。");
            }

            NarrativeExecutionResult result = _executor.Continue();

            if (!result.IsSuccess)
            {
                if (_executor != null && _executor.State == NarrativeExecutionState.Failed)
                {
                    HandleExecutionFailure(result.Message);
                }
                return result;
            }

            OpenDialogueIfNeeded();
            PresentCurrentDialogueIfNeeded();
            PresentCurrentChoiceIfNeeded();
            CompleteDialogueIfNeeded();

            return result;
        }

        /// <summary>
        /// 将玩家选择的选项 ID 转交给执行器。
        /// </summary>
        public NarrativeExecutionResult SelectChoice(string optionId)
        {
            if (_executor == null)
            {
                return NarrativeExecutionResult.Failure("当前没有正在执行的叙事。");
            }

            NarrativeExecutionResult result = _executor.SelectChoice(optionId);

            if (!result.IsSuccess)
            {
                if (_executor != null && _executor.State == NarrativeExecutionState.Failed)
                {
                    HandleExecutionFailure(result.Message);
                }
                return result;
            }

            OpenDialogueIfNeeded();
            PresentCurrentDialogueIfNeeded();
            PresentCurrentChoiceIfNeeded();
            CompleteDialogueIfNeeded();

            return result;
        }
        /// <summary>
        /// 如果执行器正在等着对话 将当前DialogueNode发送给UI。
        /// </summary>
        private void PresentCurrentDialogueIfNeeded()
        {
            if (_executor == null || _executor.State != NarrativeExecutionState.WaitingForDialogue)
            {
                return;
            }
            DialogueNode dialogue = _executor.CurrentDialogue;

            if (dialogue == null)
            {
                Debug.LogWarning("[NarrativePresenter] 当前处于对话等待状态，但 CurrentDialogue 为空。", this);
                return;
            }
            EventBus.Raise(new NarrativeDialoguePresentedEvent
                (
                dialogue.Speaker, dialogue.Text, _activeNpcId));
        }
        /// <summary>
        /// 将当前Choice节点的选项发送给UI。
        /// </summary>
        private void PresentCurrentChoiceIfNeeded()
        {
            if (_executor == null || _executor.State != NarrativeExecutionState.WaitingForChoice)
            {
                return;
            }
            ChoiceNode choice = _executor.CurrentChoice;
            if (choice == null || choice.Options == null)
            {
                Debug.LogWarning("[NarrativePresenter] 当前处于选择等待状态，但 Choice 节点或其选项为空。", this);
                return;
            }

            var optionIds = new List<string>();
            var displayTexts = new List<string>();
            foreach (ChoiceOptionData option in choice.Options)
            {
                if (option == null || string.IsNullOrWhiteSpace(option.OptionId))
                {
                    Debug.LogWarning("[NarrativePresenter] Choice 节点包含无效选项，已忽略。", this);
                    continue;
                }
                optionIds.Add(option.OptionId);
                displayTexts.Add(option.DisplayText ?? string.Empty);
            }

            if (optionIds.Count == 0)
            {
                Debug.LogWarning("[NarrativePresenter] Choice 节点没有有效选项。", this);
                return;
            }
            EventBus.Raise(new NarrativeChoicePresentedEvent
                (
                optionIds.ToArray(), displayTexts.ToArray()));
        }
        private void OnNarrativeChoiceSeleted(NarrativeChoiceSelectedEvent evt)
        {
            NarrativeExecutionResult result = SelectChoice(evt.OptionId);
            if (!result.IsSuccess)
            {
                if (_executor != null && _executor.State == NarrativeExecutionState.Failed)
                {
                    HandleExecutionFailure(result.Message);
                }
                //Debug.LogWarning("选择选项失败");
            }
        }
        private void OnDialogueAborted(DialogueAbortedEvent evt)
        {
            if (!HasActiveNarrative())
            {
                return;
            }

            _executor.StopNarrative();
            //先清空引用再发事件，避免自身再次进入取消路径
            _dialogueOpened = false;
            _activeNpcId = string.Empty;
            _executor = null;

            //通知UI收起叙事对话界面
            EventBus.Raise(new NarrativeDialogueEndedEvent());
        }

        /// <summary>
        /// 第一次进入对话或选择等待状态时，通知其他系统暂停输入。
        /// </summary>
        private void OpenDialogueIfNeeded()
        {
            if (_executor == null || _dialogueOpened)
            {
                return;
            }

            bool isWaiting = _executor.State == NarrativeExecutionState.WaitingForDialogue

                || _executor.State == NarrativeExecutionState.WaitingForChoice;

            if (!isWaiting)
            {
                return;
            }

            _dialogueOpened = true;
            EventBus.Raise(new DialogueOpenedEvent());
        }

        /// <summary>
        /// 只有正常走到 End 节点，才发布旧语义的 DialogueClosedEvent。
        /// 这样 TalkToNPC 任务仍然只会在玩家完成对话后推进。
        /// 若 End 节点声明了结局 ID，无论是否打开过对话界面都广播 EndingReachedEvent。
        /// </summary>
        private void CompleteDialogueIfNeeded()
        {
            if (_executor == null
                || _executor.State != NarrativeExecutionState.Completed)
            {
                return;
            }

            //无论是否打开过叙事界面，完成后都清掉执行器引用，避免残留 Completed 状态
            bool shouldNotify = _dialogueOpened;
            string npcId = _activeNpcId;
            string endingId = _executor.ReachedEndingId;
            _dialogueOpened = false;
            _activeNpcId = string.Empty;
            _executor = null;

            if (shouldNotify)
            {
                EventBus.Raise(new NarrativeDialogueEndedEvent());
                EventBus.Raise(new DialogueClosedEvent(npcId));
            }

            if (!string.IsNullOrWhiteSpace(endingId))
            {
                EventBus.Raise(new EndingReachedEvent(endingId));
            }
        }
        private void HandleExecutionFailure(string message)
        {
            Debug.LogError($"[NarrativePresenter] 叙事执行失败：{message}", this);

            // 先清空执行器与标志再发事件，避免自身订阅的 DialogueAbortedEvent 再次进入 OnDialogueAborted
            bool shouldNotify = _dialogueOpened;
            _dialogueOpened = false;
            _activeNpcId = string.Empty;
            _executor = null;

            //只有已经打开过叙事界面，才需要通知UI和输入系统清理
            if (shouldNotify)
            {
                EventBus.Raise(new NarrativeDialogueEndedEvent());
                //玩家恢复控制和交互
                EventBus.Raise(new DialogueAbortedEvent());
            }
        }

        /// <summary>当前是否有一段正在执行或等待玩家输入的叙事。</summary>
        private bool HasActiveNarrative()
        {
            return _executor != null
                && (_executor.State == NarrativeExecutionState.Running
                    || _executor.State == NarrativeExecutionState.WaitingForDialogue
                    || _executor.State == NarrativeExecutionState.WaitingForChoice);
        }

        public bool TryGetGameContext(out GameContext context)
        {
            context = null;

            if (_statsController == null
                || _inventoryManager == null
                || _questManager == null)
            {
                return false;
            }

            CharacterStats stats = _statsController.Stats;

            if (stats == null)
                return false;

            if (_gameContext == null)
            {
                _gameContext = new GameContext(
                    stats,
                    _inventoryManager,
                    _questManager);
            }

            context = _gameContext;
            return true;
        }
        /// <summary>
        /// 获取当前叙事上下文；如果尚未创建，则使用场景中的游戏系统创建。
        /// 存档恢复和后续对话必须共用同一个 GameContext。
        /// </summary>
        public GameContext GetOrCreateGameContext()
        {
            if (_gameContext != null)
                return _gameContext;

            if (_statsController == null ||
                _inventoryManager == null ||
                _questManager == null)
            {
                Debug.LogError(
                    "[NarrativePresenter] 无法创建 GameContext：游戏系统引用未配置。",
                    this);
                return null;
            }

            CharacterStats stats = _statsController.Stats;

            if (stats == null)
            {
                Debug.LogError(
                    "[NarrativePresenter] 无法创建 GameContext：角色属性不可用。",
                    this);
                return null;
            }

            _gameContext = new GameContext(
                stats,
                _inventoryManager,
                _questManager);

            return _gameContext;
        }
    }
}
