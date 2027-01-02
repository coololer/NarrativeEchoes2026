using NarrativeEchoes.Core;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Save;
using System.Collections.Generic;
using UnityEngine;

namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// 任务系统的 Unity 入口：持有配置表与运行时表，负责任务的生命周期与状态校验。
    /// 只处理任务规则，不碰背包 / 战斗 / 对话的内部实现；奖励发放通过 InventoryManager 的公开接口完成。
    /// 每次任务数据变化都发布 QuestChangedEvent，UI 据此重读，不轮询。
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        private readonly Dictionary<string, QuestData> _configs = new Dictionary<string, QuestData>();
        private readonly Dictionary<string, QuestRuntime> _quests = new Dictionary<string, QuestRuntime>();

        // 推进时收集被改动的任务 ID，用于遍历结束后统一发布，避免在 foreach 中改动 _quests
        private readonly List<string> _changedQuests = new List<string>();

        [SerializeField]
        [Tooltip("参与运行的任务配置清单。Awake 时逐个注册，重复或无效项会被跳过并告警。")]
        private List<QuestData> _questDatabase = new List<QuestData>();

        [SerializeField]
        [Tooltip("任务奖励的发放通道。留空时有奖励的任务无法提交，会返回 RewardNotGranted 而不是静默丢奖。")]
        private InventoryManager _inventoryManager;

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
            // 任务进度只由这三类已发生的游戏行为驱动，不轮询背包 / 战斗 / 对话
            EventBus.Subscribe<EnemyKilledEvent>(OnEnemyKilled);
            EventBus.Subscribe<ItemPickedUpEvent>(OnItemPickedUp);
            EventBus.Subscribe<DialogueClosedEvent>(OnDialogueClosed);
        }

        private void OnDisable()
        {
            // 与 OnEnable 成对：EditMode 测试与场景切换都会走到这里，漏退订会让已销毁对象继续收事件
            EventBus.Unsubscribe<EnemyKilledEvent>(OnEnemyKilled);
            EventBus.Unsubscribe<ItemPickedUpEvent>(OnItemPickedUp);
            EventBus.Unsubscribe<DialogueClosedEvent>(OnDialogueClosed);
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
        /// 奖励物品的展示名：复用背包已登记物品目录的 DisplayName，
        /// 物品未登记、显示名为空或未绑定背包时回退 ItemId。
        /// 只做只读查询，不发放物品，也不改动任何任务状态。
        /// </summary>
        public string GetRewardDisplayName(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return string.Empty;

            ItemData data = _inventoryManager != null
                ? _inventoryManager.GetItemData(itemId)
                : null;

            return data != null && !string.IsNullOrWhiteSpace(data.DisplayName)
                ? data.DisplayName
                : itemId;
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
            EventBus.Raise(new QuestChangedEvent(questId));
            return QuestOperationResult.Success;
        }

        /// <summary>
        /// 提交任务：仅 ReadyToTurnIn 可提交，先发放奖励，全部到账后转入 Completed。
        /// 背包放不下时任务留在 ReadyToTurnIn 并返回 RewardNotGranted——
        /// 「已完成」与「奖励到账」必须同时成立，不允许出现完成后奖励静默丢失。
        /// 重复提交走状态校验，已 Completed 会返回 AlreadyCompleted，因此不会重复发奖。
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

            // 发放与状态转移的顺序：先发后完成。状态已在上面锁定为 ReadyToTurnIn，
            // 因此下面的 Complete 不会因状态变化失败，奖励不会出现「发了但没完成」。
            GrantRewards(runtime);

            if (!runtime.AreAllRewardsGranted)
            {
                Debug.LogWarning(
                    $"[quest]奖励未发完，任务仍待提交：{runtime.Data.Title}（{DescribePending(runtime)}）");

                // 状态没变，但奖励账目变了（部分已发）：不通知的话 UI 仍显示「未发放」，
                // 玩家腾出空间后再提交一次，界面上的已发数量就对不上了
                EventBus.Raise(new QuestChangedEvent(questId));
                return QuestOperationResult.RewardNotGranted;
            }

            if (!runtime.Complete()) return QuestOperationResult.NotCompleted;

            Debug.Log($"[quest]提交任务：{runtime.Data.Title}");
            EventBus.Raise(new QuestChangedEvent(questId));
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
            EventBus.Raise(new QuestChangedEvent(questId));
            return QuestOperationResult.Success;
        }
        /// <summary>
        /// 从存档整体恢复任务运行时状态。
        /// 先在临时字典中完成全部验证，成功后再替换当前任务表。
        /// 不接取任务、不发放奖励、不推进任务事件。
        /// </summary>
        /// <summary>
        /// 已验证的任务恢复状态。
        /// 只能由创建它的 QuestManager 应用。
        /// </summary>
        public sealed class PreparedRestoreState
        {
            internal readonly QuestManager Owner;
            internal readonly Dictionary<string, QuestRuntime> RestoredQuests;
            internal bool IsApplied;
            internal bool IsNotified;

            internal PreparedRestoreState(
                QuestManager owner,
                Dictionary<string, QuestRuntime> restoredQuests)
            {
                Owner = owner;
                RestoredQuests = restoredQuests;
            }
        }

        /// <summary>
        /// 第一阶段：验证并准备全部任务。
        /// 不修改当前任务表，不广播 QuestChangedEvent。
        /// </summary>
        public bool TryPrepareRestore(
            QuestSaveData saveData,
            out PreparedRestoreState prepared,
            out string error)
        {
            prepared = null;
            error = null;

            if (saveData == null || saveData.Quests == null)
            {
                error = "任务存档或任务列表为空";
                return false;
            }

            Dictionary<string, QuestRuntime> restoredQuests =
                new Dictionary<string, QuestRuntime>();

            HashSet<string> seenQuestIds = new HashSet<string>();

            for (int i = 0; i < saveData.Quests.Count; i++)
            {
                QuestEntrySaveData entry = saveData.Quests[i];

                if (entry == null ||
                    string.IsNullOrWhiteSpace(entry.QuestId))
                {
                    error = $"第 {i} 条任务存档无效";
                    return false;
                }

                if (!seenQuestIds.Add(entry.QuestId))
                {
                    error = $"任务存档存在重复 ID：{entry.QuestId}";
                    return false;
                }

                if (!_configs.TryGetValue(
                    entry.QuestId, out QuestData config) ||
                    config == null)
                {
                    error = $"找不到任务配置：{entry.QuestId}";
                    return false;
                }

                QuestRuntime runtime = new QuestRuntime(config);

                if (!runtime.RestoreRuntimeState(
                    entry.State,
                    entry.Objectives,
                    entry.Rewards))
                {
                    error = $"任务状态数据无效：{entry.QuestId}";
                    return false;
                }

                restoredQuests.Add(entry.QuestId, runtime);
            }

            prepared = new PreparedRestoreState(this, restoredQuests);
            return true;
        }

        /// <summary>
        /// 第二阶段：整体替换任务运行时表。
        /// 不接取任务、不发放奖励、不推进任务事件、不通知 UI。
        /// </summary>
        public bool ApplyPreparedRestore(PreparedRestoreState prepared)
        {
            if (prepared == null)
                return false;

            if (prepared.Owner != this)
                return false;

            if (prepared.IsApplied)
                return false;

            _quests.Clear();

            foreach (KeyValuePair<string, QuestRuntime> pair
                in prepared.RestoredQuests)
            {
                _quests.Add(pair.Key, pair.Value);
            }

            prepared.IsApplied = true;
            return true;
        }

        /// <summary>
        /// 所有系统恢复完成后，再单独通知任务 UI。
        /// 只能在 Apply 成功后调用，且每份状态只能通知一次。
        /// </summary>
        public bool NotifyPreparedRestore(PreparedRestoreState prepared)
        {
            if (prepared == null)
                return false;

            if (prepared.Owner != this ||
                !prepared.IsApplied ||
                prepared.IsNotified)
            {
                return false;
            }

            prepared.IsNotified = true;

            foreach (KeyValuePair<string, QuestRuntime> pair in _quests)
            {
                EventBus.Raise(new QuestChangedEvent(pair.Key));
            }

            return true;
        }

        /// <summary>
        /// 兼容旧调用：准备、应用、通知一次完成。
        /// 全局读档协调器不要使用此方法，应分别调用三个阶段。
        /// </summary>
        public bool RestoreFromSave(QuestSaveData saveData)
        {
            if (!TryPrepareRestore(
                saveData,
                out PreparedRestoreState prepared,
                out string error))
            {
                Debug.LogWarning($"[quest]任务恢复准备失败：{error}");
                return false;
            }

            if (!ApplyPreparedRestore(prepared))
                return false;

            return NotifyPreparedRestore(prepared);
        }
        /// <summary>
        /// 发放奖励：逐条调用背包的公开接口，按实际入包数量记账，未发完的留到下次提交。
        /// 不复制背包的容量与堆叠规则——AddItem 的返回值就是唯一事实，
        /// 它返回实际入包数而不是剩余数，若把返回值当剩余量会算反。
        /// </summary>
        private void GrantRewards(QuestRuntime runtime)
        {
            IReadOnlyList<QuestRewardRuntime> rewards = runtime.Rewards;
            if (rewards.Count == 0) return;

            if (_inventoryManager == null)
            {
                // 用 Warning 而非 Error：这是场景漏配，不是代码异常，且已通过返回值
                // RewardNotGranted 明确告知调用方；Error 还会让覆盖该路径的 EditMode 测试整条判红
                Debug.LogWarning(
                    $"[quest]未配置 InventoryManager，奖励无法发放：{runtime.Data.Title}");
                return;
            }

            for (int i = 0; i < rewards.Count; i++)
            {
                QuestRewardRuntime reward = rewards[i];
                int remaining = reward.RemainingAmount;
                if (remaining <= 0) continue;

                int granted = _inventoryManager.AddItem(reward.Data.ItemId, remaining);
                if (granted <= 0) continue;

                reward.AddGranted(granted);
                Debug.Log($"[quest]奖励 {reward.Data.ItemId} ×{granted}，" +
                    $"还差 {reward.RemainingAmount}");
            }
        }

        /// <summary>把未发放的条目拼成一句日志，只在提交失败路径调用。</summary>
        private static string DescribePending(QuestRuntime runtime)
        {
            string pending = string.Empty;
            IReadOnlyList<QuestRewardRuntime> rewards = runtime.Rewards;

            for (int i = 0; i < rewards.Count; i++)
            {
                if (rewards[i].IsGranted) continue;
                if (pending.Length > 0) pending += "，";
                pending += rewards[i].Data.ItemId + " 还差 " + rewards[i].RemainingAmount;
            }

            return pending;
        }

        /// <summary>敌人被击败：推进 KillEnemy 目标。一次事件只算一次击杀。</summary>
        private void OnEnemyKilled(EnemyKilledEvent evt)
        {
            AdvanceObjectives(QuestObjectiveType.KillEnemy, evt.EnemyId, 1);
        }

        /// <summary>
        /// 玩家拾取物品：推进 CollectItem 目标。刻意不用 ItemAddedEvent ——
        /// 奖励发放同样会让背包增物，用它会让 A 任务的奖励推进 B 任务的收集目标。
        /// </summary>
        private void OnItemPickedUp(ItemPickedUpEvent evt)
        {
            AdvanceObjectives(QuestObjectiveType.CollectItem, evt.ItemId, evt.Amount);
        }

        /// <summary>
        /// 对话结束：推进 TalkToNPC 目标。只在玩家真正读完一段对话时收到，
        /// 打开对话或请求对话都不会推进。
        /// </summary>
        private void OnDialogueClosed(DialogueClosedEvent evt)
        {
            AdvanceObjectives(QuestObjectiveType.TalkToNPC, evt.NpcId, 1);
        }

        /// <summary>
        /// 三类事件共用的推进入口：遍历进行中的任务，只对「目标类型 + TargetId」同时匹配的目标累加。
        /// 只认 InProgress —— 已进入待提交 / 终态的任务不再接受进度，
        /// 避免完成瞬间被后到的事件改写，也避免已完成目标重复累加。
        /// </summary>
        private void AdvanceObjectives(
            QuestObjectiveType type,
            string targetId,
            int amount)
        {
            if (amount <= 0 || string.IsNullOrEmpty(targetId)) return;

            // 先把所有变化算完、再统一发通知：订阅方收到事件时读到的是完整状态，
            // 也不会因为回调里接取任务而改动正在遍历的 _quests
            _changedQuests.Clear();

            foreach (KeyValuePair<string, QuestRuntime> pair in _quests)
            {
                QuestRuntime runtime = pair.Value;
                if (runtime.State != QuestState.InProgress) continue;

                bool changed = false;
                for (int i = 0; i < runtime.Objectives.Count; i++)
                {
                    QuestObjectiveRuntime objective = runtime.Objectives[i];
                    if (objective.Data.ObjectiveType != type) continue;
                    if (objective.Data.TargetId != targetId) continue;

                    int applied = runtime.AddProgress(objective.Data.ObjectiveId, amount);
                    if (applied <= 0) continue;

                    changed = true;
                    Debug.Log($"[quest]{runtime.Data.Title} {objective.Data.ObjectiveId}:" +
                        $"{objective.CurrentAmount}/{objective.RequiredAmount}");
                }

                if (!changed) continue;

                if (runtime.State == QuestState.ReadyToTurnIn)
                {
                    Debug.Log($"[quest] 目标已全部完成，待提交 : {runtime.Data.Title}");
                }

                // 一次事件可能同时推进同一任务的多个目标，按任务粒度只记一次
                _changedQuests.Add(runtime.Data.QuestId);
            }

            for (int i = 0; i < _changedQuests.Count; i++)
            {
                EventBus.Raise(new QuestChangedEvent(_changedQuests[i]));
            }
        }
    }
}
