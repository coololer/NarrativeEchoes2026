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
        [Header("基础属性")]
        [SerializeField] private int _maxHP = 100;
        [SerializeField] private int _maxMP = 50;
        [SerializeField] private int _attack = 15;
        [SerializeField] private int _defense = 10;
        [SerializeField] private int _speed = 12;
        [SerializeField] private int _willpower = 10;
        [SerializeField] private int _luck = 5;

        public int MaxHP => _maxHP;
        public int MaxMP => _maxMP;
        public int Attack => _attack;
        public int Defense => _defense;
        public int Speed => _speed;
        public int Willpower => _willpower;
        public int Luck => _luck;
    }
}
