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
            // 重复交谈时会再次走到接取动作，已接取 / 已完成属于正常的幂等结果
            if (result == QuestOperationResult.Success
                || result == QuestOperationResult.AlreadyAccepted
                || result == QuestOperationResult.AlreadyCompleted)
            {
                return;
            }

            Debug.LogWarning($"接取任务失败：{QuestId}，原因：{result}");
        }
    }
}
