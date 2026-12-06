using UnityEngine;

namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 角色初始属性配置。只读资产：运行时当前值在 CharacterStats 里，不回写这里。
    /// </summary>
    [CreateAssetMenu(
        fileName = "CharacterStats",
        menuName = "NarrativeEchoes/Character/Stats")]
    public class CharacterStatsData : ScriptableObject
    {
        [Header("标识")]
        [Tooltip("稳定 ID，如 Player / Enemy。属性变化事件携带此值，供多角色时过滤")]
        [SerializeField] private string _characterId = "";

        [Header("基础属性")]
        [SerializeField] private int _maxHP = 100;
        [SerializeField] private int _maxMP = 50;
        [SerializeField] private int _attack = 15;
        [SerializeField] private int _defense = 10;
        [SerializeField] private int _speed = 12;
        [SerializeField] private int _willpower = 10;
        [SerializeField] private int _luck = 5;

        /// <summary>角色稳定 ID。为空表示调用方不区分角色，订阅方不应据此认为「就是玩家」。</summary>
        public string CharacterId => _characterId;

        public int MaxHP => _maxHP;
        public int MaxMP => _maxMP;
        public int Attack => _attack;
        public int Defense => _defense;
        public int Speed => _speed;
        public int Willpower => _willpower;
        public int Luck => _luck;

#if UNITY_EDITOR
        /// <summary>只做提示：缺 ID 不会让游戏跑不起来，但多角色时事件无法按角色过滤。</summary>
        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_characterId))
                Debug.LogWarning(
                    $"[属性配置] {name} 未填写 CharacterId，属性事件将无法区分角色", this);
        }
#endif
    }
}
