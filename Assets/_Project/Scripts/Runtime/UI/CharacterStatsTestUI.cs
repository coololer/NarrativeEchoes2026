using System;
using UnityEngine;
namespace NarrativeEchoes.UI
{   
    public class CharacterStatsTestUI : MonoBehaviour
    {
        [SerializeField]
        private NarrativeEchoes.Character.CharacterStatsController _statscontroller;
        private void OnEnable()
        {
            if (_statscontroller != null&& _statscontroller.Stats != null)
            {
                _statscontroller.Stats.HealthChanged  += OnHealthChanged;
                _statscontroller.Stats.ManaChanged += OnManaChanged;
            }
        }
        private void OnDisable()
        {
            if (_statscontroller != null && _statscontroller.Stats != null)
            {
                _statscontroller.Stats.HealthChanged -= OnHealthChanged;
                _statscontroller.Stats.ManaChanged -= OnManaChanged;
            }
        }
        private void OnManaChanged(int arg1, int arg2)
        {
            Debug.Log($"[TestUI] Mana changed from {arg1} to {arg2}");
        }

        private void OnHealthChanged(int arg1, int arg2)
        {
            Debug.Log($"[TestUI] Health changed from {arg1} to {arg2}");
        }
    }
}
