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
        //记录以及展示过的对话节点 避免重复发布展示时间
        //private 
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
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<NarrativeRequestedEvent>(OnNarrativeRequested);
            EventBus.Unsubscribe<NarrativeContinueRequestedEvent>(OnNarrativeContinueRequested);
            EventBus.Unsubscribe<NarrativeChoiceSelectedEvent>(OnNarrativeChoiceSeleted);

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
            Debug.Log($"收到叙事请求   NpcId：{evt.NpcId}，narrativeId：{evt.NarrativeId}");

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
            Debug.Log($"成功找到叙事图 ：{graph.name}");

            if (_statsController == null || _inventoryManager == null || _questManager == null)
            {
                Debug.LogError("[NarrativePresenter] 请在 Inspector 配置属性、背包和任务管理器。", this);
                return;
            }

            CharacterStats stats = _statsController.Stats;

            if (stats == null)
            {
                Debug.LogError("[NarrativePresenter] 无法取得角色属性。", this);
                return;
            }

            // 一次叙事执行期间复用同一个 GameContext，
            // 确保剧情变量不会因节点推进而丢失。
            GameContext context = new GameContext(stats, _inventoryManager, _questManager);

            _executor = new NarrativeExecutor(context);
            _activeNpcId = evt.NpcId ?? string.Empty;
            _dialogueOpened = false;

            NarrativeExecutionResult result = _executor.StartNarrative(graph);
            Debug.Log($"叙事启动结果 ：{result.IsSuccess}");

            if (!result.IsSuccess)
            {
                Debug.LogWarning($"[NarrativePresenter] 启动叙事失败：{result.Message}", this);
                _executor = null;
                _activeNpcId = string.Empty;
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
            if(!result.IsSuccess)
            {
                Debug.LogWarning($"[NarrativePresenter]推进叙事失败：{result.Message}");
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
            Debug.Log($"当前对话节点 ：{dialogue?.Speaker},Text= {dialogue?.Text}");

            if (dialogue == null)
            {
                Debug.LogWarning("[]当前处于对话等待状态 但CurrentDialogue为空");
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
            Debug.Log($"当前选择节点 ：{choice?.Options}");
            var optionIds = new List<string>();
            var displayTexts = new List<string>();
            foreach (ChoiceOptionData option in choice.Options)
            {
                if (option == null || string.IsNullOrWhiteSpace(option.OptionId))
                {
                    Debug.LogWarning("无效选项");
                    continue;
                }
                optionIds.Add(option.OptionId);
                displayTexts.Add(option.DisplayText ?? string.Empty);
            }

            if (optionIds.Count == 0)
            {
                Debug.LogWarning("没有有效选项");
                return;
            }
            EventBus.Raise(new NarrativeChoicePresentedEvent
                (
                optionIds.ToArray(),displayTexts.ToArray()));
        }
        private void OnNarrativeChoiceSeleted(NarrativeChoiceSelectedEvent evt)
        {
            NarrativeExecutionResult result = SelectChoice(evt.OptionId);
            if (!result.IsSuccess)
            {
                Debug.LogWarning("选择选项失败");
            }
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
        /// </summary>
        private void CompleteDialogueIfNeeded()
        {
            if (_executor == null

                || !_dialogueOpened
                || _executor.State != NarrativeExecutionState.Completed)
            {
                return;
            }
            EventBus.Raise(new NarrativeDialogueEndedEvent());
            EventBus.Raise(new DialogueClosedEvent(_activeNpcId));

            _dialogueOpened = false;
            _activeNpcId = string.Empty;
            _executor = null;
        }
    }
}