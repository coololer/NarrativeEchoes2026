using UnityEngine;

namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// 临时联调入口：Play 时按稳定 ID 接取一个任务，验证「注册表 → 接取 → 状态」链路。
    /// 配置由 QuestManager 的清单注册，这里只传 ID，不持有 QuestData 资产。
    /// Day 28 端到端验收后移除。
    /// </summary>
    public class QuestTestStarter : MonoBehaviour
    {
        [SerializeField]
        private QuestManager _questManager;

        [SerializeField]
        private string _questId = "quest_help_village";

        private void Start()
        {
            if (_questManager == null)
            {
                Debug.LogWarning("[QuestTest] QuestManager 未绑定", this);
                return;
            }

            QuestOperationResult result = _questManager.AcceptQuest(_questId);
            Debug.Log($"[QuestTest] 接取 {_questId}：{result}");
        }
    }
}
