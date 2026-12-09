using UnityEngine;
namespace NarrativeEchoes.Quest
{
    public class QuestTestStarter : MonoBehaviour
    {
        [SerializeField]
        private QuestManager _questManager;
        [SerializeField]
        private QuestData _questData;
        void Start()
        {
            bool accepted = _questManager.AcceptQuest(_questData);
            Debug.Log($"[QuestTest] 接取任务：{accepted}");
        }
    }
}
