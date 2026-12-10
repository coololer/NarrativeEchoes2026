using UnityEngine;
namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// 任务运行时进度。**过渡实现**：只记录第一个目标的进度与三态，
    /// 多目标与六态由 Day 23 的 QuestRuntime + QuestObjectiveRuntime 取代，
    /// 本类不在此扩展，以免与新模型并存两套状态。
    /// </summary>
    public class QuestProgress
    {
        public enum QuestState
        { 
              NotStarted,
              InProgress,
              Completed
        }
        public QuestData Data { get; }
        public QuestObjectiveData Objective { get; }
        public QuestState State { get; private set; }
        public int CurrentAmount { get; private set; }
        public int RequiredAmount => Objective == null ? 1 : Mathf.Max(1, Objective.RequiredAmount);

        public QuestProgress(QuestData data)
        {
            Data = data;
            Objective = data != null && data.Objectives != null && data.Objectives.Count > 0
                ? data.Objectives[0]
                : null;
            State = QuestState.NotStarted;
            CurrentAmount = 0;
        }

        // Start is called once before the first execution of Update after the MonoBehaviour is created
        public void Start()
        {
            if (State != QuestState.NotStarted) return;
            State = QuestState.InProgress;
        }
        public void AddProgress(int amount)
        {
            if (State != QuestState.InProgress || amount <= 0) return;
            CurrentAmount += amount;
            if (CurrentAmount >= RequiredAmount)
            {
                CurrentAmount = RequiredAmount;
                State = QuestState.Completed;
            }
        }

    }
}
