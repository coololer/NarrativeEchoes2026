namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 可受伤对象。伤害的唯一入口：任何系统要让某个单位掉血，
    /// 都必须构造 <see cref="DamageInfo"/> 并调用本接口，
    /// 不允许绕过它直接读写 CurrentHP（属性只能由 CharacterStats 修改）。
    /// </summary>
    public interface IDamageable
    {
        /// <summary>
        /// 承受一次伤害。用 in 传递避免结构体复制；
        /// 实现方负责把血量钳制在 0 以上，并保证每次实际扣血只发一次变化通知。
        /// 返回 void：调用方若需要「实际扣了多少」，应读取受击方血量差值，
        /// 不要从本方法返回值推断——这样死亡时溢出伤害不会被误当成有效伤害。
        /// </summary>
        void TakeDamage(in DamageInfo damageInfo);
    }
}
