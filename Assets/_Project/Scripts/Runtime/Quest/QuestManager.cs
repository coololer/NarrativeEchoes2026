using NarrativeEchoes.Core;
using System.Collections.Generic;
using UnityEngine;
namespace NarrativeEchoes.Quest
{
    public class QuestManager : MonoBehaviour
    {
        private readonly Dictionary<string, QuestProgress> _quests = new Dictionary<string, QuestProgress>();
        private void OnEnable()
        {
            EventBus.Subscribe<ItemAddedEvent>(OnItemAdded);
        }
        public bool AcceptQuest(QuestData data)
        {
            if (data == null) return false;
            if (string.IsNullOrWhiteSpace(data.QuestId)) return false;
            if (_quests.ContainsKey(data.QuestId)) return false;
            QuestProgress progress = new QuestProgress(data);
            progress.Start();
            _quests.Add(data.QuestId, progress);
            Debug.Log($"[quest]接受任务： {data.Title}");
            return true;
        }
        public void OnItemAdded(ItemAddedEvent evt)
        {
            if (evt.AddedAmount <= 0) return;
            foreach (KeyValuePair<string, QuestProgress> pair in _quests)
            {
                QuestProgress progress = pair.Value;
                if (progress.State != QuestProgress.QuestState.InProgress)
                    continue;
                // 过渡实现：只推进首个目标；Day 25 由「遍历全部目标 + 事件源过滤」取代
                if (progress.Objective == null)
                    continue;
                if (progress.Objective.ObjectiveType != QuestObjectiveType.CollectItem)
                    continue;
                if (progress.Objective.TargetId != evt.ItemId)
                    continue;
                progress.AddProgress(evt.AddedAmount);
                Debug.Log($"[quest]{progress.Data.Title}:" +
                    $"{progress.CurrentAmount}/{progress.RequiredAmount}");
                if (progress.State == QuestProgress.QuestState.Completed)
                {
                    Debug.Log($"[quest] 任务完成 : {progress.Data.Title}");
                }
            }
        }
    }
}
