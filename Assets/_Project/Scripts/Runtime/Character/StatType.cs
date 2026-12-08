namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 可被修正的属性类型。
    /// 第一版只开放战斗与行动顺序真正消费的三项：攻击、防御、速度。
    /// 意志与幸运目前没有任何消费方，等确实要用时再加入，
    /// 避免留下「能改但没人读」的修正通道。
    /// </summary>
    public enum StatType
    {
        /// <summary>攻击力，普通攻击伤害的被减数。</summary>
        Attack,

        /// <summary>防御力，普通攻击伤害的减数。</summary>
        Defense,

        /// <summary>速度，决定行动顺序。</summary>
        Speed
    }
}
