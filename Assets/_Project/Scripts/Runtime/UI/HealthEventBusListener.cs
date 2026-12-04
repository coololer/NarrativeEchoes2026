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
            Debug.Log ($"[EventBus UI] HP: {evt.CurrentHP}/{evt.MaxHP}");
        }
        private void OnManaChanged(ManaChangedEvent evt)
        {
            Debug.Log ($"[EventBus UI] MP: {evt.CurrentMP}/{evt.MaxMP}");
        }
    }
}
