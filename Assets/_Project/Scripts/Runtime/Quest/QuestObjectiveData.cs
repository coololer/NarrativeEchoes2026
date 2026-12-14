using System;
using UnityEngine;

namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// 描述单个任务目标的静态配置，类型 目标ID 要求数量 显示描述
    /// 纯 C# 对象，不是 MonoBehaviour：目标配置只是数据，不需要挂在场景里。
    /// </summary>
    [Serializable]
    public class QuestObjectiveData
    {
        /// <summary>目标在本任务内的唯一 ID，如 kill_slime。改它等于换目标。</summary>
        public string ObjectiveId = "";

        /// <summary>判定类型，决定由哪一类事件推进。</summary>
        public QuestObjectiveType ObjectiveType = QuestObjectiveType.CollectItem;

        /// <summary>被计数的对象稳定 ID（敌人 / 物品 / NPC），与事件携带的 ID 精确比对。</summary>
        public string TargetId = "";

        /// <summary>需要完成的数量，至少为 1。</summary>
        [Min(1)] public int RequiredAmount = 1;

        /// <summary>面向玩家的描述，如「击败 3 只史莱姆」。留空时由 UI 自行拼装。</summary>
        public string Description = "";
    }
}
