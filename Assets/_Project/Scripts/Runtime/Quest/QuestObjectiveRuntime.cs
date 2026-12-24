using System;
using UnityEngine;

namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// 单个目标的运行时进度。要求多少只读自 QuestObjectiveData，进度只写在自己身上——
    /// 写回配置资产等于把「要求收集 3 个」改成「要求收集 2 个」，且会污染所有引用它的存档。
    /// </summary>
    public class QuestObjectiveRuntime
    {
        /// <summary>该进度对应的目标配置，构造后不再替换。</summary>
        public QuestObjectiveData Data { get; }

        /// <summary>当前已完成的数量，恒在 0 与 RequiredAmount 之间。</summary>
        public int CurrentAmount { get; private set; }

        /// <summary>
        /// 目标要求数量。配置为 0 或负数时按 1 处理：运行时不能信任配置，
        /// 否则 RequiredAmount 为 0 会让目标开局即「已完成」。
        /// </summary>
        public int RequiredAmount => Data.RequiredAmount < 1 ? 1 : Data.RequiredAmount;

        /// <summary>是否已达到要求数量。</summary>
        public bool IsCompleted => CurrentAmount >= RequiredAmount;

        /// <param name="data">目标配置。为空说明调用方没有校验，直接失败而非容忍。</param>
        public QuestObjectiveRuntime(QuestObjectiveData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            Data = data;
            CurrentAmount = 0;
        }

        /// <summary>
        /// 推进进度并返回本次真正生效的数量。非正数量、已完成的目标都返回 0，
        /// 因此调用方可以据返回值判断是否要刷新 UI，而不必自己先查一次状态。
        /// </summary>
        public int AddProgress(int amount)
        {
            if (amount <= 0 || IsCompleted) return 0;

            int room = RequiredAmount - CurrentAmount;
            int applied = amount < room ? amount : room;
            CurrentAmount += applied;
            return applied;
        }
        //恢复存档中的目标进度
        public bool RestoreCurrentAmount(int amount)
        {
            if (amount < 0 || amount > RequiredAmount) return false;
            CurrentAmount = amount;
            return true;
        }
    }
}
