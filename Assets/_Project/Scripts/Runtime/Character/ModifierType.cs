namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 属性修正方式。
    /// 分两类而不是「加固定值 / 加百分比」两种字段，是因为二者的结算时机不同：
    /// 加法先全部累加，乘法把百分点求和后只乘一次，这样多个修正是可交换的，
    /// 不会因为添加顺序不同而得到不同结果。
    /// </summary>
    public enum ModifierType
    {
        /// <summary>加法修正：Value 为绝对值，直接累加到基础值上（如 +5 攻击）。</summary>
        Additive,

        /// <summary>乘法修正：Value 为百分点，10 表示 +10%（如 +10% 攻击）。</summary>
        Multiplicative
    }
}
