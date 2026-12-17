using NarrativeEchoes.Quest;
using System;
using UnityEngine;
namespace NarrativeEchoes.Narrative
{
    [Serializable]
    public sealed class AcceptQuestAction : IStoryAction
    {
        public string QuestId;
        public void Execute(GameContext context)
        {
            if (context == null || context.Quests == null) return;
            if (string.IsNullOrWhiteSpace(QuestId)) return;
            QuestOperationResult result = context.Quests.AcceptQuest(QuestId);
            if (result != QuestOperationResult.Success)
            {
                Debug.LogWarning($"接取任务失败：{QuestId}，原因：{result}");
            }
        }
    }
}
