using NarrativeEchoes.Quest;
using System;
using UnityEngine;
namespace NarrativeEchoes.Narrative
{
    [Serializable]
    public sealed class TurnInQuestAction : IStoryAction
    {
        public string QuestId;
        public void Execute(GameContext context)
        {
            if (context == null || context.Quests == null) return;
            if (string.IsNullOrWhiteSpace(QuestId)) return;
            QuestOperationResult result = context.Quests.TurnInQuest(QuestId);
            if (result != QuestOperationResult.Success)
            {
                Debug.LogWarning($"提交任务失败：{QuestId}，原因：{result}");
            }
        }
    }
}
