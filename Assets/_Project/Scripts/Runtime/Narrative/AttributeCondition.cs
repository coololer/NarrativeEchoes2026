using System;

namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 判断指定角色属性与目标值的比较结果。
    /// </summary>
    [Serializable]
    public sealed class AttributeCondition : ICondition
    {
        //要比较的角色属性
        public NarrativeAttribute Attribute;
        //比较方式
        public ComparisonOperator Comparison;
        //比较目标值
        public int TargetValue;

        /// <summary>
        /// 经 GameContext 读取属性并比较；上下文或属性不可用时返回 false。
        /// </summary>
        public bool Evaluate(GameContext context)
        {
            if (context == null)
            {
                return false;
            }

            if (!context.TryGetAttribute(Attribute, out int value))
            {
                return false;
            }

            switch (Comparison)
            {
                case ComparisonOperator.Equal:
                    return value == TargetValue;
                case ComparisonOperator.NotEqual:
                    return value != TargetValue;
                case ComparisonOperator.Greater:
                    return value > TargetValue;
                case ComparisonOperator.GreaterOrEqual:
                    return value >= TargetValue;
                case ComparisonOperator.Less:
                    return value < TargetValue;
                case ComparisonOperator.LessOrEqual:
                    return value <= TargetValue;
                default:
                    return false;
            }
        }
    }
}
