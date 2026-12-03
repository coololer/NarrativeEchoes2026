using System;
namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 角色运行时属性。纯 C# 对象，不依赖 Unity，
    /// 可以被单独单元测试，也可以被直接序列化进存档。
    /// </summary>
    public class CharacterStats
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

        public CharacterStats(CharacterStatsData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }
            // 上限为 0 会让血条填充率除零，所以 HP 强制至少 1
            MaxHP = Math.Max(1, data.MaxHP);
            MaxMP = Math.Max(0, data.MaxMP);

            CurrentHP = MaxHP;
            CurrentMP = MaxMP;

            Attack = data.Attack;
            Defense = data.Defense;
            Speed = data.Speed;
            Willpower = data.Willpower;
            Luck = data.Luck;
        }
        /// <summary>
        /// 受到伤害
        /// </summary>
        /// <param name="damage"></param>
        public void TakeDamage(int damage)
        {
            if (damage <= 0 || IsDead)
            {
                return;
            }

            CurrentHP = Math.Max(0, CurrentHP - damage);
            HealthChanged?.Invoke(CurrentHP, MaxHP);
        }

        /// <summary>
        /// 回复生命值
        /// </summary>
        /// <param name="amount"></param>
        public void Heal(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            CurrentHP = Math.Min(MaxHP, CurrentHP + amount);
            HealthChanged?.Invoke(CurrentHP, MaxHP);
        }

        /// <summary>
        /// 消耗魔法值
        /// </summary>
        /// <param name="amount"></param>
        /// <returns></returns>
        public bool UseMana(int amount)
        {
            if (amount <= 0 || CurrentMP < amount)
            {
                return false;
            }

            CurrentMP -= amount;
            ManaChanged?.Invoke(CurrentMP, MaxMP);
            return true;
        }

        /// <summary>
        /// 恢复魔法值
        /// </summary>
        /// <param name="amount"></param>
        public void RestoreMana(int amount)
        {
            if (amount <= 0)
            {
                return;

            }
            CurrentMP = Math.Min(MaxMP, CurrentMP + amount);
            ManaChanged?.Invoke(CurrentMP, MaxMP);
        }
    }
}