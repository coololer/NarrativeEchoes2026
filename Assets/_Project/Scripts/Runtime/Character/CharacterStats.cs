using NarrativeEchoes.Core;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 角色运行时属性。纯 C# 对象，不继承 MonoBehaviour。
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

        /// <summary>攻击力最终值。</summary>
        public int Attack => CalculateStat(_baseAttack, StatType.Attack);

        /// <summary>防御力最终值。</summary>
        public int Defense => CalculateStat(_baseDefense, StatType.Defense);

        /// <summary>速度最终值。</summary>
        public int Speed => CalculateStat(_baseSpeed, StatType.Speed);

        public int Willpower { get; private set; }
        public int Luck { get; private set; }

        /// <summary>当前生效的属性修正，只读给外部。</summary>
        public IReadOnlyList<StatModifier> Modifiers => _modifiers;

        private readonly int _baseAttack;
        private readonly int _baseDefense;
        private readonly int _baseSpeed;

        [SerializeReference]
        private List<StatModifier> _modifiers =
            new List<StatModifier>();

        public bool IsDead => CurrentHP <= 0;

        public string OwnerId { get; }

        /// <summary>
        /// 已通过验证的角色恢复数据。
        /// 内部持有独立的 Modifier 副本，不暴露可修改的集合。
        /// </summary>
        public sealed class PreparedRestoreState
        {
            public int CurrentHP { get; }
            public int CurrentMP { get; }

            private readonly List<StatModifier> _modifiers;

            internal bool HealthChanged { get; }
            internal bool ManaChanged { get; }

            internal bool IsApplied { get; set; }
            internal bool IsNotified { get; set; }

            internal PreparedRestoreState(
                int currentHP,
                int currentMP,
                List<StatModifier> modifiers,
                bool healthChanged,
                bool manaChanged)
            {
                CurrentHP = currentHP;
                CurrentMP = currentMP;
                _modifiers = modifiers;
                HealthChanged = healthChanged;
                ManaChanged = manaChanged;
            }

            /// <summary>
            /// 返回新的 Modifier 副本，避免待恢复数据与角色运行时数据共享对象。
            /// </summary>
            internal List<StatModifier> CreateModifierCopies()
            {
                List<StatModifier> copies =
                    new List<StatModifier>(_modifiers.Count);

                for (int i = 0; i < _modifiers.Count; i++)
                {
                    StatModifier modifier = _modifiers[i];

                    copies.Add(new StatModifier(
                        modifier.ModifierId,
                        modifier.StatType,
                        modifier.ModifierType,
                        modifier.Value));
                }

                return copies;
            }
        }

        public CharacterStats(CharacterStatsData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            OwnerId = data.CharacterId ?? string.Empty;

            MaxHP = Math.Max(1, data.MaxHP);
            MaxMP = Math.Max(0, data.MaxMP);

            CurrentHP = MaxHP;
            CurrentMP = MaxMP;

            _baseAttack = Math.Max(0, data.Attack);
            _baseDefense = Math.Max(0, data.Defense);
            _baseSpeed = Math.Max(0, data.Speed);

            Willpower = Math.Max(0, data.Willpower);
            Luck = Math.Max(0, data.Luck);
        }

        /// <summary>
        /// 添加一条属性修正。同一 ID 只允许存在一条。
        /// </summary>
        public bool AddModifier(StatModifier modifier)
        {
            if (modifier == null)
                return false;

            if (string.IsNullOrEmpty(modifier.ModifierId))
                return false;

            if (ContainsModifier(modifier.ModifierId))
                return false;

            _modifiers.Add(modifier);
            return true;
        }

        /// <summary>
        /// 按 ID 移除一条修正。
        /// </summary>
        public bool RemoveModifier(string modifierId)
        {
            if (string.IsNullOrEmpty(modifierId))
                return false;

            for (int i = 0; i < _modifiers.Count; i++)
            {
                StatModifier modifier = _modifiers[i];

                if (modifier != null &&
                    modifier.ModifierId == modifierId)
                {
                    _modifiers.RemoveAt(i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 第一阶段：验证存档数据并创建待恢复状态。
        /// 此方法不会修改当前角色，也不会发布任何事件。
        /// </summary>
        public bool TryPrepareRestore(
            int currentHP,
            int currentMP,
            IReadOnlyList<StatModifier> modifiers,
            out PreparedRestoreState prepared,
            out string error)
        {
            prepared = null;
            error = null;

            if (currentHP < 0 || currentHP > MaxHP)
            {
                error = $"CurrentHP 超出有效范围：{currentHP}，有效范围为 0 到 {MaxHP}。";
                return false;
            }

            if (currentMP < 0 || currentMP > MaxMP)
            {
                error = $"CurrentMP 超出有效范围：{currentMP}，有效范围为 0 到 {MaxMP}。";
                return false;
            }

            if (modifiers == null)
            {
                error = "Modifiers 不能为 null。";
                return false;
            }

            List<StatModifier> restoredModifiers =
                new List<StatModifier>(modifiers.Count);

            HashSet<string> modifierIds =
                new HashSet<string>();

            for (int i = 0; i < modifiers.Count; i++)
            {
                StatModifier modifier = modifiers[i];

                if (modifier == null)
                {
                    error = $"Modifiers[{i}] 不能为 null。";
                    return false;
                }

                if (string.IsNullOrWhiteSpace(modifier.ModifierId))
                {
                    error = $"Modifiers[{i}] 的 ModifierId 不能为空。";
                    return false;
                }

                if (!modifierIds.Add(modifier.ModifierId))
                {
                    error = $"发现重复的 ModifierId：{modifier.ModifierId}。";
                    return false;
                }

                if (!Enum.IsDefined(typeof(StatType), modifier.StatType))
                {
                    error = $"Modifier {modifier.ModifierId} 的 StatType 无效。";
                    return false;
                }

                if (!Enum.IsDefined(typeof(ModifierType), modifier.ModifierType))
                {
                    error = $"Modifier {modifier.ModifierId} 的 ModifierType 无效。";
                    return false;
                }

                // 深拷贝，不能继续引用调用方传入的对象。
                restoredModifiers.Add(new StatModifier(
                    modifier.ModifierId,
                    modifier.StatType,
                    modifier.ModifierType,
                    modifier.Value));
            }

            // 只创建准备数据，不修改 CharacterStats 当前状态。
            prepared = new PreparedRestoreState(
                currentHP,
                currentMP,
                restoredModifiers,
                CurrentHP != currentHP,
                CurrentMP != currentMP);

            return true;
        }

        /// <summary>
        /// 第二阶段：应用已经验证过的恢复数据。
        /// notify=false 时只修改状态，不发布事件。
        /// </summary>
        public void ApplyPreparedRestore(
            PreparedRestoreState prepared,
            bool notify = true)
        {
            if (prepared == null)
                throw new ArgumentNullException(nameof(prepared));

            if (prepared.IsApplied)
                throw new InvalidOperationException(
                    "这份 PreparedRestoreState 已经应用过，不能重复应用。");

            // 这里不再做存档数据验证。
            // Prepare 阶段已经完成完整验证。
            CurrentHP = prepared.CurrentHP;
            CurrentMP = prepared.CurrentMP;
            _modifiers = prepared.CreateModifierCopies();

            prepared.IsApplied = true;

            if (notify)
                NotifyPreparedRestore(prepared);
        }

        /// <summary>
        /// 在所有系统都完成静默恢复后，统一通知 HP / MP 监听者。
        /// 同一份准备数据只允许通知一次。
        /// </summary>
        public void NotifyPreparedRestore(
            PreparedRestoreState prepared)
        {
            if (prepared == null)
                throw new ArgumentNullException(nameof(prepared));

            if (!prepared.IsApplied)
            {
                throw new InvalidOperationException(
                    "必须先 ApplyPreparedRestore，才能发送恢复通知。");
            }

            if (prepared.IsNotified)
            {
                throw new InvalidOperationException(
                    "这份恢复数据已经发送过通知，不能重复通知。");
            }

            prepared.IsNotified = true;

            if (prepared.HealthChanged)
            {
                HealthChanged?.Invoke(CurrentHP, MaxHP);

                EventBus.Raise(
                    new HealthChangedEvent(
                        OwnerId,
                        CurrentHP,
                        MaxHP));
            }

            if (prepared.ManaChanged)
            {
                ManaChanged?.Invoke(CurrentMP, MaxMP);

                EventBus.Raise(
                    new ManaChangedEvent(
                        OwnerId,
                        CurrentMP,
                        MaxMP));
            }
        }

        /// <summary>
        /// 兼容旧接口：准备、应用并通知。
        /// 原有调用方和旧测试可以继续使用。
        /// </summary>
        public bool RestoreRuntimeState(
            int currentHP,
            int currentMP,
            IReadOnlyList<StatModifier> modifiers)
        {
            if (!TryPrepareRestore(
                    currentHP,
                    currentMP,
                    modifiers,
                    out PreparedRestoreState prepared,
                    out _))
            {
                return false;
            }

            ApplyPreparedRestore(prepared);
            return true;
        }

        private bool ContainsModifier(string modifierId)
        {
            for (int i = 0; i < _modifiers.Count; i++)
            {
                StatModifier modifier = _modifiers[i];

                if (modifier != null &&
                    modifier.ModifierId == modifierId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 计算属性最终值：基础值 + 加法修正，再乘以百分比修正。
        /// </summary>
        private int CalculateStat(int baseValue, StatType statType)
        {
            int additive = 0;
            int percent = 0;

            for (int i = 0; i < _modifiers.Count; i++)
            {
                StatModifier modifier = _modifiers[i];

                if (modifier == null ||
                    modifier.StatType != statType)
                {
                    continue;
                }

                if (modifier.ModifierType == ModifierType.Additive)
                    additive += modifier.Value;
                else
                    percent += modifier.Value;
            }

            if (additive == 0 && percent == 0)
                return baseValue;

            double raw =
                (baseValue + additive) * (100 + percent) / 100.0;

            int result = (int)Math.Round(
                raw,
                MidpointRounding.AwayFromZero);

            return Math.Max(0, result);
        }

        /// <summary>受到伤害。</summary>
        public void TakeDamage(int damage)
        {
            if (damage <= 0 || IsDead)
                return;

            CurrentHP = Math.Max(0, CurrentHP - damage);

            HealthChanged?.Invoke(CurrentHP, MaxHP);

            EventBus.Raise(
                new HealthChangedEvent(
                    OwnerId,
                    CurrentHP,
                    MaxHP));
        }

        public void TakeDamage(in DamageInfo damageInfo)
        {
            TakeDamage(damageInfo.Amount);
        }

        /// <summary>回复生命值。</summary>
        public void Heal(int amount)
        {
            if (amount <= 0 || IsDead)
                return;

            int previousHP = CurrentHP;
            CurrentHP = Math.Min(MaxHP, CurrentHP + amount);

            if (CurrentHP == previousHP)
                return;

            HealthChanged?.Invoke(CurrentHP, MaxHP);

            EventBus.Raise(
                new HealthChangedEvent(
                    OwnerId,
                    CurrentHP,
                    MaxHP));
        }

        /// <summary>消耗魔法值。</summary>
        public bool UseMana(int amount)
        {
            if (amount <= 0 || CurrentMP < amount)
                return false;

            CurrentMP -= amount;

            ManaChanged?.Invoke(CurrentMP, MaxMP);

            EventBus.Raise(
                new ManaChangedEvent(
                    OwnerId,
                    CurrentMP,
                    MaxMP));

            return true;
        }

        /// <summary>恢复魔法值。</summary>
        public void RestoreMana(int amount)
        {
            if (amount <= 0)
                return;

            int previousMP = CurrentMP;
            CurrentMP = Math.Min(MaxMP, CurrentMP + amount);

            if (CurrentMP == previousMP)
                return;

            ManaChanged?.Invoke(CurrentMP, MaxMP);

            EventBus.Raise(
                new ManaChangedEvent(
                    OwnerId,
                    CurrentMP,
                    MaxMP));
        }

        /// <summary>
        /// 把当前生命与法力恢复到上限。
        /// 属性修正集合不受影响。
        /// </summary>
        public void ResetToFull()
        {
            bool healthChanged = CurrentHP != MaxHP;
            bool manaChanged = CurrentMP != MaxMP;

            CurrentHP = MaxHP;
            CurrentMP = MaxMP;

            if (healthChanged)
            {
                HealthChanged?.Invoke(CurrentHP, MaxHP);

                EventBus.Raise(
                    new HealthChangedEvent(
                        OwnerId,
                        CurrentHP,
                        MaxHP));
            }

            if (manaChanged)
            {
                ManaChanged?.Invoke(CurrentMP, MaxMP);

                EventBus.Raise(
                    new ManaChangedEvent(
                        OwnerId,
                        CurrentMP,
                        MaxMP));
            }
        }
    }
}