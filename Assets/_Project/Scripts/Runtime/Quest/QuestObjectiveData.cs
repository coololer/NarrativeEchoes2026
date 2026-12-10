using System;
using UnityEngine;

namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// 单个任务目标的静态配置，只描述「要做什么」。玩家做到哪一步由运行时对象另存，
    /// 运行期绝不写回这里——写回等于把「要求收集 3 个」改成「要求收集 2 个」。
    /// 字段公开且用 PascalCase，是为了让 Unity 序列化与将来的存档共用同一份定义。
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
