using System;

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
        /// 复用 CharacterStats.TakeDamage：下限钳制与 HealthChanged 事件都在那里完成，
        /// 此处只做差值统计，因此致死溢出时返回值是目标的剩余血量而非伤害值。
        /// </summary>
        public static int ApplyBasicAttack(
            BattleUnit attacker,
            BattleUnit defender)
        {
            int damage = CalculateBasicAttackDamage(attacker, defender);
            if (damage <= 0)
                return 0;

            int previousHP = defender.Stats.CurrentHP;
            defender.Stats.TakeDamage(damage);
            return previousHP - defender.Stats.CurrentHP;
        }
    }
}
