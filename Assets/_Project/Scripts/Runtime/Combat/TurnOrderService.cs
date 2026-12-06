using System;
using System.Collections.Generic;

namespace NarrativeEchoes.Combat
{
    /// <summary>
    /// 战斗行动顺序计算。
    /// 根据速度从高到低排列存活单位，速度相同时保持传入列表中的原始顺序。
    /// 纯 C# 静态实现：不依赖 MonoBehaviour，不持有状态，可在单测中直接调用。
    /// </summary>
    public static class TurnOrderService
    {
        /// <summary>
        /// 生成行动顺序队列。返回值是新的列表，不修改调用者传入的列表；
        /// 列表中保存的仍是原有 BattleUnit 引用，不复制属性对象。
        /// </summary>
        public static List<BattleUnit> BuildOrder(
            IReadOnlyList<BattleUnit> units)
        {
            if (units == null)
            {
                throw new ArgumentNullException(nameof(units));
            }

            List<BattleUnit> result = new List<BattleUnit>(units.Count);
            for (int i = 0; i < units.Count; i++)
            {
                BattleUnit unit = units[i];
                if (unit == null)
                {
                    throw new ArgumentException(
                        "参战单位列表不能包含 null。",
                        nameof(units));
                }

                // 已死亡的单位不能行动，不进入队列
                if (unit.IsAlive)
                {
                    result.Add(unit);
                }
            }

            // 稳定插入排序：只在前一个单位速度更低时交换位置。
            // 速度相同时不交换，因此保留原始顺序。
            for (int i = 1; i < result.Count; i++)
            {
                BattleUnit current = result[i];
                int j = i - 1;
                while (j >= 0 &&
                       result[j].Stats.Speed < current.Stats.Speed)
                {
                    result[j + 1] = result[j];
                    j--;
                }

                result[j + 1] = current;
            }

            return result;
        }
    }
}
