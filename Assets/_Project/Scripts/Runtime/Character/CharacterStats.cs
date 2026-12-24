using NarrativeEchoes.Core;
using System;
using System.Collections.Generic;
using UnityEngine;
namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 角色运行时属性。纯 C# 对象，不继承 MonoBehaviour、不需要挂场景，
    /// 可以被单独单元测试，也可以被直接序列化进存档。
    /// 引 UnityEngine 只为 [SerializeReference] 标注：修正集合要保留多态能力，
    /// 将来派生不同修正类型时存档结构不必改。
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

        /// <summary>攻击力最终值：（基础值 + 加法修正和）×(1 + 乘法修正百分点和)。</summary>
        public int Attack => CalculateStat(_baseAttack, StatType.Attack);

        /// <summary>防御力最终值，计算规则同 <see cref="Attack"/>。</summary>
        public int Defense => CalculateStat(_baseDefense, StatType.Defense);

        /// <summary>速度最终值，计算规则同 <see cref="Attack"/>。</summary>
        public int Speed => CalculateStat(_baseSpeed, StatType.Speed);

        /// <summary>意志：当前没有修正通道，直接是配置值。</summary>
        public int Willpower { get; private set; }

        /// <summary>幸运：当前没有修正通道，直接是配置值。</summary>
        public int Luck { get; private set; }
        //当前生效的属性修正 只读给存档系统或其他
        public IReadOnlyList<StatModifier> Modifiers => _modifiers;
        // 基础值只在构造时写入，之后不再变化；
        // 修正只影响最终值的计算，绝不回写配置资产。
        private readonly int _baseAttack;
        private readonly int _baseDefense;
        private readonly int _baseSpeed;

        // 修正集合。只由 AddModifier / RemoveModifier 维护，
        // 标 [SerializeReference] 是为派生修正类型与存档预留多态位。
        [SerializeReference] private List<StatModifier> _modifiers =
            new List<StatModifier>();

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

            // 基础值单独留存，最终值由修正实时算出
            _baseAttack = Math.Max(0, data.Attack);
            _baseDefense = Math.Max(0, data.Defense);
            _baseSpeed = Math.Max(0, data.Speed);

            // 意志与幸运暂无修正通道，直接取配置值
            Willpower = Math.Max(0, data.Willpower);
            Luck = Math.Max(0, data.Luck);
        }

        /// <summary>
        /// 添加一条属性修正。同一 ID 只允许存在一条：
        /// 重复添加返回 false 而不是叠加，避免同一个 Buff 被重复挂上时数值翻倍。
        /// </summary>
        public bool AddModifier(StatModifier modifier)
        {
            if (modifier == null)
            {
                return false;
            }

            // 空 ID 既无法查重也无法精确移除，视为非法输入
            if (string.IsNullOrEmpty(modifier.ModifierId))
            {
                return false;
            }

            if (ContainsModifier(modifier.ModifierId))
            {
                return false;
            }

            _modifiers.Add(modifier);
            return true;
        }

        /// <summary>
        /// 按 ID 移除一条修正，属性随之回到添加前的值。
        /// 移除不存在的 ID 返回 false，集合保持不变。
        /// </summary>
        public bool RemoveModifier(string modifierId)
        {
            if (string.IsNullOrEmpty(modifierId))
            {
                return false;
            }

            for (int i = 0; i < _modifiers.Count; i++)
            {
                StatModifier modifier = _modifiers[i];
                if (modifier != null && modifier.ModifierId == modifierId)
                {
                    _modifiers.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 从存档恢复角色运行时状态。
        /// 先完整验证输入，再一次性替换数据，避免非法存档造成半恢复。
        /// </summary>
        public bool RestoreRuntimeState(
            int currentHP,
            int currentMP,
            IReadOnlyList<StatModifier> modifiers)
        {
            // 第一阶段：验证基础数值。
            if (currentHP < 0 || currentHP > MaxHP)
                return false;

            if (currentMP < 0 || currentMP > MaxMP)
                return false;

            if (modifiers == null)
                return false;

            // 先构造新集合。验证期间不修改当前角色状态。
            List<StatModifier> restoredModifiers =
                new List<StatModifier>(modifiers.Count);

            HashSet<string> modifierIds = new HashSet<string>();

            for (int i = 0; i < modifiers.Count; i++)
            {
                StatModifier modifier = modifiers[i];

                if (modifier == null)
                    return false;

                if (string.IsNullOrWhiteSpace(modifier.ModifierId))
                    return false;

                if (!modifierIds.Add(modifier.ModifierId))
                    return false;

                if (!Enum.IsDefined(typeof(StatType), modifier.StatType))
                    return false;

                if (!Enum.IsDefined(typeof(ModifierType), modifier.ModifierType))
                    return false;

                // 创建副本，避免恢复后继续引用调用方传入的可变对象。
                restoredModifiers.Add(
                    new StatModifier(
                        modifier.ModifierId,
                        modifier.StatType,
                        modifier.ModifierType,
                        modifier.Value));
            }

            // 第二阶段：全部验证通过，才正式修改角色状态。
            bool healthChanged = CurrentHP != currentHP;
            bool manaChanged = CurrentMP != currentMP;

            CurrentHP = currentHP;
            CurrentMP = currentMP;

            _modifiers = restoredModifiers;

            // 复用现有事件契约，让已经订阅的 UI 更新。
            if (healthChanged)
            {
                HealthChanged?.Invoke(CurrentHP, MaxHP);
                EventBus.Raise(
                    new HealthChangedEvent(OwnerId, CurrentHP, MaxHP));
            }

            if (manaChanged)
            {
                ManaChanged?.Invoke(CurrentMP, MaxMP);
                EventBus.Raise(
                    new ManaChangedEvent(OwnerId, CurrentMP, MaxMP));
            }

            return true;
        }

        /// <summary>指定 ID 的修正是否已经存在。</summary>
        private bool ContainsModifier(string modifierId)
        {
            for (int i = 0; i < _modifiers.Count; i++)
            {
                StatModifier modifier = _modifiers[i];
                if (modifier != null && modifier.ModifierId == modifierId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 计算某项属性的最终值：先累加全部加法修正，再乘「1 + 百分点和」。
        /// 取整固定在实现里：四舍五入且中点远离零（27.5 → 28）。
        /// 用整数百分点而不是 1.1 这类小数，避免二进制误差把 27.5 算成 27.4999…。
        /// 结果为负时钳到 0：负攻击会让伤害公式出现负值，止步在属性层比传给下游更安全。
        /// </summary>
        private int CalculateStat(int baseValue, StatType statType)
        {
            int additive = 0;
            int percent = 0;

            for (int i = 0; i < _modifiers.Count; i++)
            {
                StatModifier modifier = _modifiers[i];
                if (modifier == null || modifier.StatType != statType)
                {
                    continue;
                }

                if (modifier.ModifierType == ModifierType.Additive)
                {
                    additive += modifier.Value;
                }
                else
                {
                    percent += modifier.Value;
                }
            }

            if (additive == 0 && percent == 0)
            {
                return baseValue;
            }

            double raw = (baseValue + additive) * (100 + percent) / 100.0;
            int result = (int)Math.Round(raw, MidpointRounding.AwayFromZero);
            return Math.Max(0, result);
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

        /// <summary>
        /// 把当前生命与法力恢复到上限。
        /// 用于重开战斗这类「回到初始状态」的场合：Heal / RestoreMana 对已死亡单位无效，
        /// 只有这里能把阵亡单位拉回可战斗状态。属性修正集合不受影响，仍需单独清理。
        /// </summary>
        public void ResetToFull()
        {
            bool healthChanged = CurrentHP != MaxHP;
            bool manaChanged = CurrentMP != MaxMP;

            CurrentHP = MaxHP;
            CurrentMP = MaxMP;

            // 已经是满状态时一条通知都不发，避免重开战斗时 UI 收到无意义的刷新
            if (healthChanged)
            {
                HealthChanged?.Invoke(CurrentHP, MaxHP);
                EventBus.Raise(new HealthChangedEvent(OwnerId, CurrentHP, MaxHP));
            }

            if (manaChanged)
            {
                ManaChanged?.Invoke(CurrentMP, MaxMP);
                EventBus.Raise(new ManaChangedEvent(OwnerId, CurrentMP, MaxMP));
            }
        }
    }
}