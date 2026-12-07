using System;
using NarrativeEchoes.Character;

namespace NarrativeEchoes.Combat
{
    /// <summary>
    /// 战斗伤害结算。当前版本只处理普通攻击。
    /// 只负责「这次攻击造成多少伤害」，不负责选择目标、不推进回合、不发战斗事件；
    /// HP 扣除与属性变化全部交给 CharacterStats，避免与它的判死 / 钳制逻辑重复。
    /// </summary>
    public static class CombatResolver
    {
        /// <summary>
        /// 计算普通攻击伤害，不修改任何角色属性。
        /// 公式为 max(1, 攻击 - 防御)：保底 1 点，避免防御高于攻击时普通攻击完全无效。
        /// 任一方已死亡时返回 0，表示这次攻击不成立。
        /// </summary>
        public static int CalculateBasicAttackDamage(
            BattleUnit attacker,
            BattleUnit defender)
        {
            if (attacker == null)
                throw new ArgumentNullException(nameof(attacker));
            if (defender == null)
                throw new ArgumentNullException(nameof(defender));

            if (!attacker.IsAlive || !defender.IsAlive)
                return 0;

            int damage = attacker.Stats.Attack - defender.Stats.Defense;
            return Math.Max(1, damage);
        }

        /// <summary>
        /// 执行普通攻击，返回目标实际扣除的 HP。
        /// 伤害统一从 <see cref="IDamageable"/> 入口提交，普通攻击固定为 Physical 类型；
        /// 下限钳制与 HealthChanged 事件仍由 CharacterStats 完成，此处只做差值统计，
        /// 因此致死溢出时返回值是目标的剩余血量而非伤害值。
        /// </summary>
        public static int ApplyBasicAttack(
            BattleUnit attacker,
            BattleUnit defender)
        {
            int damage = CalculateBasicAttackDamage(attacker, defender);
            if (damage <= 0)
                return 0;

            int previousHP = defender.Stats.CurrentHP;

            // 用接口类型接收而非直接调具体类：伤害入口只有这一个，
            // 将来加抗性 / 护盾 / 类型修正时只需改 CharacterStats 的实现，
            // 不必回头翻每一处调用点。
            IDamageable target = defender.Stats;
            target.TakeDamage(
                new DamageInfo(attacker.UnitId, damage, DamageType.Physical));

            return previousHP - defender.Stats.CurrentHP;
        }
    }
}
