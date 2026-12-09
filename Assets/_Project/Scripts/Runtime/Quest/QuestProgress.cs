using UnityEngine;
namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// Tracks任务运行时进度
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
        public QuestState State { get; private set; }
        public int CurrentAmount { get; private set; }
        public int RequiredAmount => Data.RequiredAmount;

        public QuestProgress(QuestData data)
        {
            Data = data;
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
