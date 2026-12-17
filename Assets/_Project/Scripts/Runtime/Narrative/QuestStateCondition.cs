using NarrativeEchoes.Quest;
using System;
using UnityEngine;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 判断指定任务是否处于目标状态
    /// </summary>
    [Serializable]
    public sealed class QuestStateCondition : ICondition
    {
        public string QuestId;
        public QuestState RequiredState;
        public bool Evaluate(GameContext context)
        {
            return context != null &&
                context.HasQuestState(QuestId, RequiredState);
        }
    }
}
