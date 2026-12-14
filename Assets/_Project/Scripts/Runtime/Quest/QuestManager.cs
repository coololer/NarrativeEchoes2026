using NarrativeEchoes.Core;
using System.Collections.Generic;
using UnityEngine;

namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// 任务系统的 Unity 入口：持有配置表与运行时表，负责任务的生命周期与状态校验。
    /// 只处理任务规则，不碰背包 / 战斗 / 对话的内部实现；奖励发放留到 Day 26。
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        private readonly Dictionary<string, QuestData> _configs = new Dictionary<string, QuestData>();
        private readonly Dictionary<string, QuestRuntime> _quests = new Dictionary<string, QuestRuntime>();

        [SerializeField]
        [Tooltip("参与运行的任务配置清单。Awake 时逐个注册，重复或无效项会被跳过并告警。")]
        private List<QuestData> _questDatabase = new List<QuestData>();

        /// <summary>全部运行时任务（含已完成 / 已失败），供 UI 遍历；外部只读。</summary>
        public IReadOnlyCollection<QuestRuntime> Quests => _quests.Values;

        private void Awake()
        {
            for (int i = 0; i < _questDatabase.Count; i++)
            {
                QuestData data = _questDatabase[i];
                if (RegisterQuest(data)) continue;

                Debug.LogWarning(
                    $"[任务配置] 第 {i} 项注册失败（ID 为空或重复）：{(data == null ? "null" : data.QuestId)}",
                    this);
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ItemAddedEvent>(OnItemAdded);
        }

        private void OnDisable()
        {
            // 与 OnEnable 成对：EditMode 测试与场景切换都会走到这里，漏退订会让已销毁对象继续收事件
            EventBus.Unsubscribe<ItemAddedEvent>(OnItemAdded);
        }

        /// <summary>
        /// 注册任务配置。ID 为空、引用为空、ID 重复时返回 false，且不覆盖已有条目——
        /// 覆盖会让已接取的运行时指向另一份资产，进度与配置就此错配。
        /// </summary>
        public bool RegisterQuest(QuestData data)
        {
            if (data == null) return false;
            if (string.IsNullOrWhiteSpace(data.QuestId)) return false;
            if (_configs.ContainsKey(data.QuestId)) return false;

            _configs.Add(data.QuestId, data);
            return true;
        }

        /// <summary>按稳定 ID 取任务配置，未注册返回 null。</summary>
        public QuestData GetQuestData(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return null;
            return _configs.TryGetValue(questId, out QuestData data) ? data : null;
        }

        /// <summary>按稳定 ID 取运行时任务，尚未接取返回 null。</summary>
        public QuestRuntime GetQuestRuntime(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return null;
            return _quests.TryGetValue(questId, out QuestRuntime runtime) ? runtime : null;
        }

        /// <summary>
        /// 查询任务状态。未接取或未注册时返回 false —— 不用枚举默认值冒充 Available，
        /// 否则调用方无法区分「没这个任务」和「任务可接取」。
        /// </summary>
        public bool TryGetQuestState(string questId, out QuestState state)
        {
            QuestRuntime runtime = GetQuestRuntime(questId);
            if (runtime == null)
            {
                state = QuestState.Locked;
                return false;
            }

            state = runtime.State;
            return true;
        }

        /// <summary>
        /// 接取任务：Available → InProgress。重复接取、已完成 / 已失败且配置不允许重复时，
        /// 分别返回 AlreadyAccepted / AlreadyCompleted / AlreadyFailed。
        /// </summary>
        public QuestOperationResult AcceptQuest(string questId)
        {
            if (string.IsNullOrWhiteSpace(questId)) return QuestOperationResult.InvalidConfig;

            QuestData data = GetQuestData(questId);
            if (data == null) return QuestOperationResult.QuestNotFound;

            if (_quests.TryGetValue(questId, out QuestRuntime existing))
            {
                switch (existing.State)
                {
                    case QuestState.InProgress:
                    case QuestState.ReadyToTurnIn:
                        return QuestOperationResult.AlreadyAccepted;

                    case QuestState.Completed:
                        if (!data.AllowRepeat) return QuestOperationResult.AlreadyCompleted;
                        break;

                    case QuestState.Failed:
                        if (!data.AllowRepeat) return QuestOperationResult.AlreadyFailed;
                        break;

                    default:
                        // Locked / Available 不应出现在运行时表里：条目只在 Start 成功后写入
                        return QuestOperationResult.InvalidTransition;
                }
            }

            QuestRuntime runtime = new QuestRuntime(data);
            if (!runtime.Start()) return QuestOperationResult.InvalidTransition;

            _quests[questId] = runtime;
            Debug.Log($"[quest]接取任务：{data.Title}");
            return QuestOperationResult.Success;
        }

        /// <summary>
        /// 提交任务：仅 ReadyToTurnIn 可提交，转入 Completed。
        /// 奖励发放留到 Day 26，这里只做状态转移，避免两处各写一份。
        /// </summary>
        public QuestOperationResult TurnInQuest(string questId)
        {
            if (string.IsNullOrWhiteSpace(questId)) return QuestOperationResult.InvalidConfig;

            if (!_configs.ContainsKey(questId)) return QuestOperationResult.QuestNotFound;

            QuestRuntime runtime = GetQuestRuntime(questId);
            if (runtime == null) return QuestOperationResult.QuestNotFound;

            switch (runtime.State)
            {
                case QuestState.Completed:
                    return QuestOperationResult.AlreadyCompleted;

                case QuestState.Failed:
                    return QuestOperationResult.AlreadyFailed;

                case QuestState.ReadyToTurnIn:
                    break;

                default:
                    // InProgress / Available / Locked：目标没做完，不能提交
                    return QuestOperationResult.NotCompleted;
            }

            if (!runtime.Complete()) return QuestOperationResult.NotCompleted;

            Debug.Log($"[quest]提交任务：{runtime.Data.Title}");
            return QuestOperationResult.Success;
        }

        /// <summary>任务失败：仅 InProgress 可判失败。待提交状态返回 InvalidTransition。</summary>
        public QuestOperationResult FailQuest(string questId)
        {
            if (string.IsNullOrWhiteSpace(questId)) return QuestOperationResult.InvalidConfig;

            if (!_configs.ContainsKey(questId)) return QuestOperationResult.QuestNotFound;

            QuestRuntime runtime = GetQuestRuntime(questId);
            if (runtime == null) return QuestOperationResult.QuestNotFound;

            switch (runtime.State)
            {
                case QuestState.Completed:
                    return QuestOperationResult.AlreadyCompleted;

                case QuestState.Failed:
                    return QuestOperationResult.AlreadyFailed;

                case QuestState.InProgress:
                    break;

                default:
                    return QuestOperationResult.InvalidTransition;
            }

            if (!runtime.Fail()) return QuestOperationResult.InvalidTransition;

            Debug.Log($"[quest]任务失败：{runtime.Data.Title}");
            return QuestOperationResult.Success;
        }

        /// <summary>
        /// 过渡实现：只处理物品增加事件与 CollectItem 目标，Day 25 补齐击杀 / 对话，
        /// 并把「遍历全部目标 + 事件源过滤」收敛成统一入口。
        /// </summary>
        public void OnItemAdded(ItemAddedEvent evt)
        {
            if (evt.AddedAmount <= 0) return;

            foreach (KeyValuePair<string, QuestRuntime> pair in _quests)
            {
                QuestRuntime runtime = pair.Value;
                if (runtime.State != QuestState.InProgress) continue;

                for (int i = 0; i < runtime.Objectives.Count; i++)
                {
                    QuestObjectiveRuntime objective = runtime.Objectives[i];
                    if (objective.Data.ObjectiveType != QuestObjectiveType.CollectItem) continue;
                    if (objective.Data.TargetId != evt.ItemId) continue;

                    int applied = runtime.AddProgress(objective.Data.ObjectiveId, evt.AddedAmount);
                    if (applied <= 0) continue;

                    Debug.Log($"[quest]{runtime.Data.Title} {objective.Data.ObjectiveId}:" +
                        $"{objective.CurrentAmount}/{objective.RequiredAmount}");
                }

                if (runtime.State == QuestState.ReadyToTurnIn)
                {
                    Debug.Log($"[quest] 目标已全部完成，待提交 : {runtime.Data.Title}");
                }
            }
        }
    }
}
