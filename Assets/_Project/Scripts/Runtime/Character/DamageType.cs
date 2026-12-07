namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 伤害类型。第一版只用于标记来源与预留扩展点，不参与任何计算。
    /// 将来加入抗性 / 免疫时，由 CharacterStats 的伤害入口按类型查表，
    /// 而不是让攻击方自己减伤——否则同一份公式会散落在技能、AI、Buff 各处。
    /// </summary>
    public enum DamageType
    {
        /// <summary>物理伤害：普通攻击、武器。默认值，序列化缺省时落到这里。</summary>
        Physical,

        /// <summary>魔法伤害：技能与法术。</summary>
        Magical,

        /// <summary>真实伤害：无视减伤，按数值直接扣除。</summary>
        True
    }
}
