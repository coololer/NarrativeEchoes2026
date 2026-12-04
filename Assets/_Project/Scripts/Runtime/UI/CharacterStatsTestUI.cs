using NarrativeEchoes.Character;
using System;
using UnityEngine;
namespace NarrativeEchoes.UI
{   
    public class CharacterStatsTestUI : MonoBehaviour
    {
        [SerializeField]
        private NarrativeEchoes.Character.CharacterStatsController _statscontroller;
        private CharacterStats _subscribedStats;

        private void OnEnable()
        {
            if (_statscontroller == null)
                return;
            _subscribedStats = _statscontroller.Stats;
            if (_subscribedStats != null)
            {
                _subscribedStats.HealthChanged += OnHealthChanged;
                _subscribedStats.ManaChanged += OnManaChanged;
            }
        }
        private void OnDisable()
        {
            if (_subscribedStats != null)
            {
                _subscribedStats.HealthChanged -= OnHealthChanged;
                _subscribedStats.ManaChanged -= OnManaChanged;
                _subscribedStats = null;
            }
        }
        private void OnManaChanged(int currentMP, int maxMP)
        {
            Debug.Log($"[TestUI] MP {currentMP} to {maxMP}",this);
        }

        private void OnHealthChanged(int currentHP, int maxHP)
        {
            Debug.Log($"[TestUI] HP {currentHP} to {maxHP}",this);
        }
    }
}
