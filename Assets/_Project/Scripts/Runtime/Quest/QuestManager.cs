using NarrativeEchoes.Core;
using System.Collections.Generic;
using UnityEngine;

namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// 任务系统的 Unity 入口：持有运行时对象、接取任务、接收事件并推进进度。
    /// 只负责任务规则，不碰背包 / 战斗 / 对话的内部实现；奖励发放留到 Day 26。
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        private readonly Dictionary<string, QuestRuntime> _quests = new Dictionary<string, QuestRuntime>();

        private void OnEnable()
        {
            EventBus.Subscribe<ItemAddedEvent>(OnItemAdded);
        }

        /// <summary>接取任务并进入 InProgress。ID 为空、已接取、配置无效时返回 false。</summary>
        public bool AcceptQuest(QuestData data)
        {
            if (data == null) return false;
            if (string.IsNullOrWhiteSpace(data.QuestId)) return false;
            if (_quests.ContainsKey(data.QuestId)) return false;

            QuestRuntime runtime = new QuestRuntime(data);
            if (!runtime.Start()) return false;

            _quests.Add(data.QuestId, runtime);
            Debug.Log($"[quest]接受任务： {data.Title}");
            return true;
        }

        /// <summary>
        /// 过渡实现：只处理物品增加事件与 CollectItem 目标，Day 25 补齐击杀 / 对话，
        /// 并把「遍历全部目标 + 事件源过滤」收敛成统一入口。
        /// </summary>
        public void OnItemAdded(ItemAddedEvent evt)
        {
            if (evt.AddedAmount <= 0) return;

            foreach (KeyValuePair<string, QuestRuntime> pair in _quests)
            {
                QuestRuntime runtime = pair.Value;
                if (runtime.State != QuestState.InProgress) continue;

                for (int i = 0; i < runtime.Objectives.Count; i++)
                {
                    QuestObjectiveRuntime objective = runtime.Objectives[i];
                    if (objective.Data.ObjectiveType != QuestObjectiveType.CollectItem) continue;
                    if (objective.Data.TargetId != evt.ItemId) continue;

                    int applied = runtime.AddProgress(objective.Data.ObjectiveId, evt.AddedAmount);
                    if (applied <= 0) continue;

                    Debug.Log($"[quest]{runtime.Data.Title} {objective.Data.ObjectiveId}:" +
                        $"{objective.CurrentAmount}/{objective.RequiredAmount}");
                }

                if (runtime.State == QuestState.ReadyToTurnIn)
                {
                    Debug.Log($"[quest] 目标已全部完成，待提交 : {runtime.Data.Title}");
                }
            }
        }
    }
}
