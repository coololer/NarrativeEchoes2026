using System;
using System.Collections.Generic;

namespace NarrativeEchoes.Save
{
    /// <summary>
    /// 玩家运行时状态。
    /// 不保存 CharacterStats 或 Transform 对象本身。
    /// </summary>
    [Serializable]
    public class PlayerSaveData
    {
        public int CurrentHP;
        public int CurrentMP;

        /// <summary>
        /// 角色当前拥有的属性修正。
        /// </summary>
        public List<StatModifierSaveData> Modifiers = new List<StatModifierSaveData>();

        /// <summary>
        /// 玩家世界坐标。
        /// </summary>
        public float PositionX;
        public float PositionY;
        public float PositionZ;

        /// <summary>
        /// 玩家 Y 轴朝向角度。
        /// </summary>
        public float RotationY;
    }

    /// <summary>
    /// 属性修正的存档结构。
    /// 使用整数保存枚举值，避免 DTO 依赖运行时枚举类型。
    /// </summary>
    [Serializable]
    public class StatModifierSaveData
    {
        public string ModifierId;

        // 对应 StatType：Attack、Defense、Speed
        public int StatType;

        // 对应 ModifierType：Additive、Multiplicative
        public int ModifierType;

        public int Value;
    }
}