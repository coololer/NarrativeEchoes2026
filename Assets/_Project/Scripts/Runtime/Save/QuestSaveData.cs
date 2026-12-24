using System;
using System.Collections.Generic;

namespace NarrativeEchoes.Save
{
    /// <summary>
    /// 所有任务的运行时存档。
    /// </summary>
    [Serializable]
    public class QuestSaveData
    {
        public List<QuestEntrySaveData> Quests = new List<QuestEntrySaveData>();
    }

    /// <summary>
    /// 一条任务的存档。
    /// </summary>
    [Serializable]
    public class QuestEntrySaveData
    {
        public string QuestId;

        // 对应 QuestState 的枚举数值
        public int State;

        public List<QuestObjectiveSaveData> Objectives = new List<QuestObjectiveSaveData>();
        public List<QuestRewardSaveData> Rewards = new List<QuestRewardSaveData>();
    }

    /// <summary>
    /// 任务目标进度。
    /// ObjectiveId 是项目已有的稳定目标 ID。
    /// </summary>
    [Serializable]
    public class QuestObjectiveSaveData
    {
        public string ObjectiveId;
        public int CurrentAmount;
    }

    /// <summary>
    /// 任务奖励发放进度。
    /// </summary>
    [Serializable]
    public class QuestRewardSaveData
    {
        public string ItemId;
        public int GrantedAmount;
    }
}