using System;
using System.Collections.Generic;

namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// 一个任务的运行时状态：当前状态 + 各目标进度。组合而非继承——
    /// 任务只负责把「哪几个目标」组织起来，单个目标的进度规则归 QuestObjectiveRuntime。
    /// 状态推进只走本类的方法；QuestData 只读，任何路径都不回写。
    /// </summary>
    public class QuestRuntime
    {
        private readonly List<QuestObjectiveRuntime> _objectives = new List<QuestObjectiveRuntime>();

        /// <summary>该运行时对应的任务配置，构造后不再替换。</summary>
        public QuestData Data { get; }

        /// <summary>当前状态。外部只能读，推进必须经由 Start / AddProgress。</summary>
        public QuestState State { get; private set; }

        /// <summary>各目标运行时，顺序与 QuestData.Objectives 一致（跳过空条目）。</summary>
        public IReadOnlyList<QuestObjectiveRuntime> Objectives => _objectives;

        /// <param name="data">任务配置。为空说明调用方没有校验，直接失败而非容忍。</param>
        public QuestRuntime(QuestData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            Data = data;
            State = QuestState.Available;
            BuildObjectives(data);
        }

        /// <summary>
        /// 全部目标是否已完成。没有目标的任务返回 false——空目标属于配置错误，
        /// 若按「全部完成」处理，它会在接取瞬间就变成待提交。
        /// </summary>
        public bool AreAllObjectivesCompleted
        {
            get
            {
                if (_objectives.Count == 0) return false;
                for (int i = 0; i < _objectives.Count; i++)
                {
                    if (!_objectives[i].IsCompleted) return false;
                }
                return true;
            }
        }

        /// <summary>按稳定 ID 取目标运行时，找不到返回 null。</summary>
        public QuestObjectiveRuntime FindObjective(string objectiveId)
        {
            if (string.IsNullOrEmpty(objectiveId)) return null;
            for (int i = 0; i < _objectives.Count; i++)
            {
                if (_objectives[i].Data.ObjectiveId == objectiveId) return _objectives[i];
            }
            return null;
        }

        /// <summary>按序号取目标运行时，越界返回 null。</summary>
        public QuestObjectiveRuntime GetObjectiveAt(int index)
        {
            if (index < 0 || index >= _objectives.Count) return null;
            return _objectives[index];
        }

        /// <summary>指定目标是否已完成；目标不存在时返回 false，避免调用方误判为完成。</summary>
        public bool IsObjectiveCompleted(string objectiveId)
        {
            QuestObjectiveRuntime objective = FindObjective(objectiveId);
            return objective != null && objective.IsCompleted;
        }

        /// <summary>接取任务：Available → InProgress。当前状态不是 Available 时返回 false。</summary>
        public bool Start()
        {
            if (State != QuestState.Available) return false;
            State = QuestState.InProgress;
            return true;
        }

        /// <summary>
        /// 推进指定目标的进度，返回本次实际生效的数量。
        /// 只有 InProgress 状态生效；推进后若全部目标完成，自动进入 ReadyToTurnIn——
        /// 判定放在这里而不是调用方，是为了让「何时算完成」只有一处定义。
        /// </summary>
        public int AddProgress(string objectiveId, int amount)
        {
            if (State != QuestState.InProgress || amount <= 0) return 0;

            QuestObjectiveRuntime objective = FindObjective(objectiveId);
            if (objective == null) return 0;

            int applied = objective.AddProgress(amount);
            if (applied > 0 && AreAllObjectivesCompleted)
            {
                State = QuestState.ReadyToTurnIn;
            }
            return applied;
        }

        /// <summary>
        /// 由配置生成目标运行时。空条目跳过：这类错误已由 QuestData.OnValidate 在编辑期提示，
        /// 运行时若抛异常会让整条任务无法接取。
        /// </summary>
        private void BuildObjectives(QuestData data)
        {
            IReadOnlyList<QuestObjectiveData> configs = data.Objectives;
            if (configs == null) return;

            for (int i = 0; i < configs.Count; i++)
            {
                QuestObjectiveData objective = configs[i];
                if (objective == null) continue;
                _objectives.Add(new QuestObjectiveRuntime(objective));
            }
        }
    }
}
