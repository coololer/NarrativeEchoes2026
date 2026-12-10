using System.Collections.Generic;
using UnityEngine;

namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// 一个任务的静态配置：只描述「要做什么、给什么奖励」。
    /// 玩家做到哪一步是运行时对象的事，运行期绝不写回这里——
    /// 否则同一份配置会记住上一周目的进度，新档开局就显示已完成。
    /// 目标改成配置列表而非三段固定字段，是为让「一个任务几个目标」由数据决定，
    /// 增加目标不必改代码。
    /// </summary>
    [CreateAssetMenu(
        fileName = "NewQuest",
        menuName = "NarrativeEchoes/Quest/QuestData")]
    public class QuestData : ScriptableObject
    {
        [Header("标识")]
        [Tooltip("稳定 ID，存档与叙事节点按此引用；改 ID 等于换任务")]
        [SerializeField] private string _questId = "";

        [Header("展示信息")]
        [SerializeField] private string _questTitle = "";
        [SerializeField, TextArea(2, 4)] private string _description = "";

        [Header("规则")]
        [Tooltip("勾选后可在完成后再次接取，奖励按次发放；不勾则一次性任务")]
        [SerializeField] private bool _allowRepeat;

        [Header("任务目标")]
        [Tooltip("全部目标完成才算达成，列表顺序即界面展示顺序")]
        [SerializeField] private List<QuestObjectiveData> _objectives = new List<QuestObjectiveData>();

        [Header("物品奖励")]
        [Tooltip("提交任务时经 InventoryManager 发放；留空表示无物品奖励")]
        [SerializeField] private List<QuestItemRewardData> _itemRewards = new List<QuestItemRewardData>();

        /// <summary>任务稳定 ID。为空表示尚未配置，引用方应视为无效配置。</summary>
        public string QuestId => _questId;

        /// <summary>任务标题。未配置时返回空串，不返回 null。</summary>
        public string Title => _questTitle;

        /// <summary>任务描述。未配置时返回空串，不返回 null。</summary>
        public string Description => _description;

        /// <summary>是否允许完成后再次接取。</summary>
        public bool AllowRepeat => _allowRepeat;

        /// <summary>目标配置列表，只读视图；运行时进度不在此处。</summary>
        public IReadOnlyList<QuestObjectiveData> Objectives => _objectives;

        /// <summary>物品奖励列表，只读视图；发放由 QuestManager 负责。</summary>
        public IReadOnlyList<QuestItemRewardData> ItemRewards => _itemRewards;

        /// <summary>按序号取目标配置，越界返回 null，调用方需判空。</summary>
        public QuestObjectiveData GetObjectiveAt(int index)
        {
            if (_objectives == null || index < 0 || index >= _objectives.Count) return null;
            return _objectives[index];
        }

        /// <summary>按稳定 ID 取目标配置，找不到返回 null。</summary>
        public QuestObjectiveData FindObjective(string objectiveId)
        {
            if (_objectives == null || string.IsNullOrEmpty(objectiveId)) return null;
            for (int i = 0; i < _objectives.Count; i++)
            {
                QuestObjectiveData objective = _objectives[i];
                if (objective != null && objective.ObjectiveId == objectiveId) return objective;
            }
            return null;
        }

#if UNITY_EDITOR
        /// <summary>
        /// 只做编辑器提示与就地纠正，不是运行时防线：运行时仍要按空 ID / 零数量判空。
        /// 数量小于 1 直接改写为 1，与 ItemData 的处理保持一致。
        /// </summary>
        private void OnValidate()
        {
            ValidateIdentity();
            ValidateObjectives();
            ValidateRewards();
        }

        private void ValidateIdentity()
        {
            if (string.IsNullOrWhiteSpace(_questId))
                Debug.LogWarning($"[任务配置] {name} 未填写 QuestId，任务无法被稳定引用", this);

            if (string.IsNullOrWhiteSpace(_questTitle))
                Debug.LogWarning($"[任务配置] {name} 未填写标题，任务列表将无法展示", this);
        }

        private void ValidateObjectives()
        {
            if (_objectives == null || _objectives.Count == 0)
            {
                Debug.LogWarning($"[任务配置] {name} 没有任何目标，接取后永远无法完成", this);
                return;
            }

            HashSet<string> seen = new HashSet<string>();
            for (int i = 0; i < _objectives.Count; i++)
            {
                QuestObjectiveData objective = _objectives[i];
                if (objective == null)
                {
                    Debug.LogWarning($"[任务配置] {name} 的第 {i + 1} 个目标为空，运行时将被跳过", this);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(objective.ObjectiveId))
                {
                    Debug.LogWarning($"[任务配置] {name} 的第 {i + 1} 个目标缺少 ObjectiveId", this);
                }
                else if (!seen.Add(objective.ObjectiveId))
                {
                    Debug.LogWarning(
                        $"[任务配置] {name} 的目标 ID 重复：{objective.ObjectiveId}，进度会串到一起", this);
                }

                if (string.IsNullOrWhiteSpace(objective.TargetId))
                {
                    Debug.LogWarning(
                        $"[任务配置] {name} 的目标 {objective.ObjectiveId} 缺少 TargetId，事件永远匹配不上", this);
                }

                if (objective.RequiredAmount < 1)
                {
                    objective.RequiredAmount = 1;
                    Debug.LogWarning(
                        $"[任务配置] {name} 的目标 {objective.ObjectiveId} 数量小于 1，已纠正为 1", this);
                }
            }
        }

        private void ValidateRewards()
        {
            if (_itemRewards == null || _itemRewards.Count == 0) return;

            for (int i = 0; i < _itemRewards.Count; i++)
            {
                QuestItemRewardData reward = _itemRewards[i];
                if (reward == null)
                {
                    Debug.LogWarning($"[任务配置] {name} 的第 {i + 1} 条奖励为空，提交时将被跳过", this);
                    continue;
                }

                if (string.IsNullOrWhiteSpace(reward.ItemId))
                {
                    Debug.LogWarning(
                        $"[任务配置] {name} 的第 {i + 1} 条奖励缺少 ItemId，无法发放", this);
                }

                if (reward.Amount < 1)
                {
                    reward.Amount = 1;
                    Debug.LogWarning(
                        $"[任务配置] {name} 的奖励 {reward.ItemId} 数量小于 1，已纠正为 1", this);
                }
            }
        }
#endif
    }
}
