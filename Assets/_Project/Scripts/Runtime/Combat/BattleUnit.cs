using System;
using NarrativeEchoes.Character;

namespace NarrativeEchoes.Combat
{
    /// <summary>
    /// 战斗单位：战斗系统看到的「谁在打」。
    /// 组合而非继承 CharacterStats —— 属性对象不知道自己正在战斗，
    /// 战斗结束后同一个 <see cref="CharacterStats"/> 实例仍可被背包、对话、存档继续使用，
    /// 也不会出现「BattleUnit 一份 HP、CharacterStats 一份 HP」的双数据源。
    /// </summary>
    public class BattleUnit
    {
        /// <summary>战斗内唯一标识。创建时应传 <see cref="CharacterStats.OwnerId"/>，避免同一角色出现两套身份。</summary>
        public string UnitId { get; }

        /// <summary>界面与日志显示用名称。</summary>
        public string DisplayName { get; }

        /// <summary>角色运行时属性。战斗只通过它读写数值，不复制、不缓存。</summary>
        public CharacterStats Stats { get; }

        /// <summary>是否还能行动。直接转发属性对象的死亡判定，不单独维护血量。</summary>
        public bool IsAlive => !Stats.IsDead;

        public BattleUnit(string unitId, string displayName, CharacterStats stats)
        {
            if (unitId == null)
            {
                throw new ArgumentNullException(nameof(unitId));
            }
            if (displayName == null)
            {
                throw new ArgumentNullException(nameof(displayName));
            }
            if (stats == null)
            {
                throw new ArgumentNullException(nameof(stats));
            }

            UnitId = unitId;
            DisplayName = displayName;
            Stats = stats;
        }
    }
}
