using System;
using UnityEngine;
namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 设置一个叙事运行时变量
    /// </summary>
    [Serializable]
    public sealed class SetStoryVariableAction : IStoryAction
    {
        public string VariableKey;
        public int Value;
        public void Execute(GameContext context)
        {
            if (context == null) return;
            if(string.IsNullOrWhiteSpace(VariableKey))
            {
                return;
            }
            context.SetStoryVariable(VariableKey ,Value);
        }
    }
}