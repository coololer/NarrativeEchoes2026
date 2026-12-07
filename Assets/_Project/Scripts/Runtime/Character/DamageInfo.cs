namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 一次伤害请求的完整描述。只带数据、不带对象引用，
    /// 因此能被日志、存档与单元测试直接构造。
    /// 用 readonly struct 配合 <see cref="IDamageable.TakeDamage(in DamageInfo)"/>：
    /// 免去复制，同时保证受击方无法篡改传入的数值。
    /// </summary>
    public readonly struct DamageInfo
    {
        private readonly string _source;

        /// <summary>
        /// 攻击者的稳定 ID，用于仇恨归属与伤害统计。
        /// 允许为空串（环境伤害、脚本直接扣除都没有攻击者），
        /// 但**绝不为 null**：即使拿到 default 结构体或构造时传 null，读到的也是空串，
        /// 订阅方可以直接取值比较而无需判空。
        /// </summary>
        public string Source => _source ?? string.Empty;

        /// <summary>
        /// 伤害数值。非正数会被受击方直接忽略（不扣血、不发事件），
        /// 由 <see cref="CharacterStats.TakeDamage(int)"/> 统一判定，本结构体不做校验。
        /// </summary>
        public readonly int Amount;

        /// <summary>伤害类型。第一版不参与计算，仅随请求一起传递。</summary>
        public readonly DamageType DamageType;

        public DamageInfo(string source, int amount, DamageType damageType)
        {
            _source = source;
            Amount = amount;
            DamageType = damageType;
        }
    }
}
