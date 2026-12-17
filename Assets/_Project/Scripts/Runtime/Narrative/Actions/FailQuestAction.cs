using NarrativeEchoes.Quest;
using System;
using UnityEngine;
namespace NarrativeEchoes.Narrative
{
    [Serializable]
    public sealed class FailQuestAction : IStoryAction
    {
        public string QuestId;
        public void Execute(GameContext context)
        {
            if (context == null || context.Quests == null) return;
            if (string.IsNullOrWhiteSpace(QuestId)) return;
            QuestOperationResult result = context.Quests.FailQuest(QuestId);
            if (result != QuestOperationResult.Success)
            {
                Debug.LogWarning($"任务失败操作：{QuestId}，原因：{result}");
            }
        }
    }
}