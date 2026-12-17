using System;
using NarrativeEchoes.Character;
using UnityEngine;

namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 通过叙事事件为角色添加属性修正。
    /// </summary>
    [Serializable]
    public sealed class AddStatModifierAction : IStoryAction
    {
        public string ModifierId;
        public StatType StatType;
        public ModifierType ModifierType;
        public int Value;

        public void Execute(GameContext context)
        {
            if (context == null || context.Stats == null)
            {
                Debug.LogWarning("AddStatModifierAction 执行失败：角色属性上下文为空。");
                return;
            }

            if (string.IsNullOrWhiteSpace(ModifierId))
            {
                Debug.LogWarning("AddStatModifierAction 执行失败：ModifierId 不能为空。");
                return;
            }

            if (Value == 0)
            {
                Debug.LogWarning("AddStatModifierAction 执行失败：修正值不能为 0。");
                return;
            }

            var modifier = new StatModifier(ModifierId, StatType, ModifierType, Value);
            bool added = context.Stats.AddModifier(modifier);

            if (!added)
            {
                Debug.LogWarning($"属性修正添加失败，可能存在重复 ID：{ModifierId}");
            }
        }
    }
}