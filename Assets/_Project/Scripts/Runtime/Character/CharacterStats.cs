using NarrativeEchoes.Core;
using System;
namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 角色运行时属性。纯 C# 对象，不依赖 Unity，
    /// 可以被单独单元测试，也可以被直接序列化进存档。
    /// </summary>
    public class CharacterStats : IDamageable
    {
        /// <summary>参数为「当前值, 上限」。</summary>
        public event Action<int, int> HealthChanged;
        public event Action<int, int> ManaChanged;

        public int MaxHP { get; private set; }
        public int CurrentHP { get; private set; }
        public int MaxMP { get; private set; }
        public int CurrentMP { get; private set; }
        public int Attack { get; private set; }
        public int Defense { get; private set; }
        public int Speed { get; private set; }
        public int Willpower { get; private set; }
        public int Luck { get; private set; }

        public bool IsDead => CurrentHP <= 0;

        /// <summary>
        /// 属性所属角色的稳定 ID，转发给 EventBus 的属性事件，供多角色时过滤。
        /// 取配置里的 CharacterId；配置缺失时为空串，订阅方不应把空串当成玩家。
        /// </summary>
        public string OwnerId { get; }

        public CharacterStats(CharacterStatsData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            OwnerId = data.CharacterId ?? string.Empty;
            // 上限为 0 会让血条填充率除零，所以 HP 强制至少 1
            MaxHP = Math.Max(1, data.MaxHP);
            MaxMP = Math.Max(0, data.MaxMP);

            CurrentHP = MaxHP;
            CurrentMP = MaxMP;

            Attack = Math.Max (0,data.Attack);
            Defense = Math.Max(0, data.Defense);
            Speed = Math.Max(0, data.Speed);
            Willpower = Math.Max(0, data.Willpower);
            Luck = Math.Max(0, data.Luck);
        }
        /// <summary>
        /// 受到伤害
        /// </summary>
        /// <param name="damage"></param>
        public void TakeDamage(int damage)
        {
            if (damage <= 0 || IsDead)return ;

            CurrentHP = Math.Max(0, CurrentHP - damage);
            //局部事件
            HealthChanged?.Invoke(CurrentHP, MaxHP);
            //全局事件
            EventBus.Raise(new HealthChangedEvent(OwnerId, CurrentHP, MaxHP));
        }

        /// <summary>
        /// 统一伤害入口：通过 IDamageable 承伤。
        /// 第一版 DamageType 不参与计算，直接转交给 TakeDamage(int)，
        /// 使「血量钳制在 0 以上」「非正数忽略」「一次扣血一次通知」只有一份实现。
        /// </summary>
        public void TakeDamage(in DamageInfo damageInfo)
        {
            TakeDamage(damageInfo.Amount);
        }

        /// <summary>
        /// 回复生命值
        /// </summary>
        /// <param name="amount"></param>
        public void Heal(int amount)
        {
            if (amount <= 0 || IsDead) return;

            int previousHP = CurrentHP;
            CurrentHP = Math.Min(MaxHP, CurrentHP + amount);

            if (CurrentHP == previousHP) return;

            HealthChanged?.Invoke(CurrentHP, MaxHP);
            EventBus.Raise(new HealthChangedEvent(OwnerId, CurrentHP, MaxHP));
        }

        /// <summary>
        /// 消耗魔法值
        /// </summary>
        /// <param name="amount"></param>
        /// <returns></returns>
        public bool UseMana(int amount)
        {
            if (amount <= 0 || CurrentMP < amount) return false;

            CurrentMP -= amount;
            ManaChanged?.Invoke(CurrentMP, MaxMP);
            EventBus.Raise(new ManaChangedEvent(OwnerId, CurrentMP, MaxMP));
            return true;
        }

        /// <summary>
        /// 恢复魔法值
        /// </summary>
        /// <param name="amount"></param>
        public void RestoreMana(int amount)
        {
            if (amount <= 0) return;

            int previousMP = CurrentMP;
            CurrentMP = Math.Min(MaxMP, CurrentMP + amount);
            if (CurrentMP == previousMP) return;

            ManaChanged?.Invoke(CurrentMP, MaxMP);
            EventBus.Raise(new ManaChangedEvent(OwnerId, CurrentMP, MaxMP));
        }
    }
}