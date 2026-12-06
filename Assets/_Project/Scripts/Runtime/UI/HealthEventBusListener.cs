using NarrativeEchoes.Core;
using UnityEngine;
namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 监听全局生命值事件监听
    /// </summary>
    public class HealthEventBusListener : MonoBehaviour
    {
        private void OnEnable()
        {
            EventBus.Subscribe<HealthChangedEvent>(OnHealthChanged);//泛型订阅
            EventBus.Subscribe<ManaChangedEvent>(OnManaChanged);
        }
        private void OnDisable()
        {
            EventBus.Unsubscribe<HealthChangedEvent>(OnHealthChanged);
            EventBus.Unsubscribe<ManaChangedEvent>(OnManaChanged);
        }
        private void OnHealthChanged(HealthChangedEvent evt)
        {
            Debug.Log($"[EventBus UI] {Describe(evt.OwnerId)} HP: {evt.CurrentHP}/{evt.MaxHP}");
        }
        private void OnManaChanged(ManaChangedEvent evt)
        {
            Debug.Log($"[EventBus UI] {Describe(evt.OwnerId)} MP: {evt.CurrentMP}/{evt.MaxMP}");
        }

        /// <summary>日志用的角色标识，未配置时明确标出，避免误以为就是玩家。</summary>
        private static string Describe(string ownerId)
        {
            return string.IsNullOrWhiteSpace(ownerId) ? "(未指定角色)" : ownerId;
        }
    }
}
