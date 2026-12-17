using System;

namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 判断剧情变量当前是否为真或假；变量以非 0 为真，未设置按假处理。
    /// </summary>
    [Serializable]
    public sealed class StoryVariableCondition : ICondition
    {
        //要检查的剧情变量键
        public string VariableKey;
        //期望变量为真（true）还是假（false）
        public bool ExpectedTrue = true;

        /// <summary>
        /// 经 GameContext 读取变量并比较；上下文为空或键为空时返回 false。
        /// </summary>
        public bool Evaluate(GameContext context)
        {
            if (context == null || string.IsNullOrWhiteSpace(VariableKey))
            {
                return false;
            }

            bool actualTrue = context.TryGetStoryVariable(VariableKey, out int value) && value != 0;
            return actualTrue == ExpectedTrue;
        }
    }
}
