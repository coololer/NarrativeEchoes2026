using System;

namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 一条属性修正。用「来源 ID + 数值」描述一次可逆的属性变化，
    /// 装备、Buff、叙事奖励共用同一种结构，CharacterStats 也只接受这一种输入。
    /// 标 [Serializable] 且字段公开，是为了 Unity 序列化与存档序列化共用同一份定义；
    /// 使用 class 而非 struct，是为了让持有它的集合字段可以标 [SerializeReference]，
    /// 将来派生不同修正类型（如按回合结束的 Buff）时不必改动存档结构。
    /// 纯 C# 对象，不是 MonoBehaviour：修正只是一条数据，不需要挂在场景里。
    /// </summary>
    [Serializable]
    public class StatModifier
    {
        /// <summary>修正来源的唯一标识，如 Weapon_Attack_Bonus。用于查重与精确移除。</summary>
        public string ModifierId;

        /// <summary>被修正的属性。</summary>
        public StatType StatType;

        /// <summary>修正方式：加法或乘法。</summary>
        public ModifierType ModifierType;

        /// <summary>修正量。加法为绝对值；乘法为百分点，10 表示 +10%。</summary>
        public int Value;

        public StatModifier(
            string modifierId,
            StatType statType,
            ModifierType modifierType,
            int value)
        {
            ModifierId = modifierId;
            StatType = statType;
            ModifierType = modifierType;
            Value = value;
        }
    }
}
