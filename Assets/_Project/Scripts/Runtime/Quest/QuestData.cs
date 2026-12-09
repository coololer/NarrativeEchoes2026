using UnityEngine;
namespace NarrativeEchoes.Quest
{
    [CreateAssetMenu(
        fileName = "NewQuest",
        menuName = "NarrativeEchoes/Quest/QuestData")]
    public class QuestData : ScriptableObject
    {
        [Header("任务基础信息")]
        [SerializeField]
        private string _questId;
        [SerializeField]
        private string _questName;
        [SerializeField]
        private string _description;
        [Header("收集目标")]
        [SerializeField]
        private string _targetItemId;
        [SerializeField, Min(1)]
        private int _requiredAmount = 1;

        public string QuestId => _questId;
        public string QuestName => _questName;
        public string Description => _description;
        public string TargetItemId => _targetItemId;
        public int RequiredAmount =>Mathf.Max (1,_requiredAmount);
    }
}
