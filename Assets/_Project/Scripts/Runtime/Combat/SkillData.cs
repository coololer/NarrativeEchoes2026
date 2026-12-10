using UnityEngine;

namespace NarrativeEchoes.Combat
{
    /// <summary>
    /// 技能配置。只保存「技能是什么」，不负责「技能怎么打出去」——
    /// 释放、命中判定、伤害计算、冷却与消耗都由战斗流程后续实现，
    /// 本类不引用 CharacterStats 与 BattleController，也不会修改任何运行时状态。
    /// </summary>
    [CreateAssetMenu(
        fileName = "SkillData",
        menuName = "NarrativeEchoes/Combat/Skill Data")]
    public class SkillData : ScriptableObject
    {
        [Header("标识")]
        [Tooltip("稳定 ID，存档与技能表按此引用，改名等于换技能")]
        [SerializeField] private string _skillId = "";

        [Tooltip("面向玩家的显示名，可与 SkillId 不同")]
        [SerializeField] private string _displayName = "";

        [Header("数值")]
        [Tooltip("基础威力，供后续伤害公式读取；当前版本不参与任何结算")]
        [SerializeField, Min(0)] private int _power;

        /// <summary>技能稳定 ID。为空表示尚未配置，引用方应视为无效配置。</summary>
        public string SkillId => _skillId;

        /// <summary>显示名。未配置时返回空串，不返回 null。</summary>
        public string DisplayName => _displayName;

        /// <summary>基础威力。当前仅作配置保存，战斗流程尚未读取。</summary>
        public int Power => _power;

#if UNITY_EDITOR
        /// <summary>只做提示，不阻断保存：缺 ID 只影响引用稳定性，不影响工程编译。</summary>
        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_skillId))
                Debug.LogWarning(
                    $"[技能配置] {name} 未填写 SkillId，技能无法被稳定引用", this);

            if (string.IsNullOrWhiteSpace(_displayName))
                Debug.LogWarning(
                    $"[技能配置] {name} 未填写显示名称，界面上将无法展示", this);
        }
#endif
    }
}
