using System;
using System.Collections.Generic;
using UnityEngine;

namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 组合条件。AND 要求全部满足（空集合为真）；OR 要求至少一个满足（空集合为假）；
    /// NOT 对子条件的 AND 结果取反（空集合为假）。空子条件按假处理。
    /// </summary>
    [Serializable]
    public sealed class CompositeCondition : ICondition
    {
        //组合方式
        public CompositeOperator Operator;
        //子条件列表
        [SerializeReference]
        public List<ICondition> Conditions = new List<ICondition>();

        /// <summary>
        /// 按组合方式判断；上下文为空时返回 false。
        /// </summary>
        public bool Evaluate(GameContext context)
        {
            if (context == null)
            {
                return false;
            }

            int count = Conditions == null ? 0 : Conditions.Count;

            switch (Operator)
            {
                case CompositeOperator.And:
                    for (int i = 0; i < count; i++)
                    {
                        if (!EvaluateChild(Conditions[i], context))
                        {
                            return false;
                        }
                    }

                    return true;

                case CompositeOperator.Or:
                    for (int i = 0; i < count; i++)
                    {
                        if (EvaluateChild(Conditions[i], context))
                        {
                            return true;
                        }
                    }

                    return false;

                case CompositeOperator.Not:
                    for (int i = 0; i < count; i++)
                    {
                        if (!EvaluateChild(Conditions[i], context))
                        {
                            return true;
                        }
                    }

                    return false;

                default:
                    return false;
            }
        }

        private static bool EvaluateChild(ICondition condition, GameContext context)
        {
            return condition != null && condition.Evaluate(context);
        }
    }
}
