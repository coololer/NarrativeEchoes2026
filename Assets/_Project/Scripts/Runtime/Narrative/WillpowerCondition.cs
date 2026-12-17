using System;
using UnityEngine;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 判断意志力值是否达到指定门槛
    /// </summary>
    [Serializable]
    public sealed class WillpowerCondition : ICondition
    {
        public int MinimumValue;
        public bool Evaluate(GameContext context)
        {
            return context != null &&
                context.Stats != null &&
                context.Stats.Willpower >= MinimumValue;
        }
    }
}