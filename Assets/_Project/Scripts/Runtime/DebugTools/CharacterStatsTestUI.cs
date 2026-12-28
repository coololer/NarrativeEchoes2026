using NarrativeEchoes.Character;
using UnityEngine;

namespace NarrativeEchoes.DebugTools
{
    /// <summary>
    /// 属性变化日志组件（未挂任何场景，仅保留作历史参考，后续可删除）。
    /// 仅编辑器与开发构建生效：Release 构建剥离字段与生命周期，只保留空壳。
    /// </summary>
    public class CharacterStatsTestUI : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField]
        private CharacterStatsController _statscontroller;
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
#endif
    }
}
