using System;
using NarrativeEchoes.Character;
using UnityEngine;

namespace NarrativeEchoes.Narrative
{
    /// <summary>
    /// 通过修正ID移除角色属性修正
    /// </summary>
    [Serializable]
    public sealed class RemoveStatModifierAction : IStoryAction
    {
        public string ModifierId;

        public void Execute(GameContext context)
        {
            if (context == null || context.Stats == null)
            {
                Debug.LogWarning("RemoveStatModifierAction 执行失败：角色属性上下文为空。");
                return;
            }

            if (string.IsNullOrWhiteSpace(ModifierId))
            {
                Debug.LogWarning("RemoveStatModifierAction 执行失败：ModifierId 不能为空。");
                return;
            }
            bool removed = context.Stats.RemoveModifier(ModifierId);

            if (!removed)
            {
                Debug.LogWarning($"属性修正失败，未找到 ID：{ModifierId}");
            }
        }
    }
}