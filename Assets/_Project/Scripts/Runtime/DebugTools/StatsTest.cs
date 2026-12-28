using NarrativeEchoes.Character;
using UnityEngine;

namespace NarrativeEchoes.DebugTools
{
    /// <summary>
    /// 早期属性手测组件（未挂任何场景，保留作历史参考，后续可删除）。
    /// 仅编辑器与开发构建生效：Release 构建剥离字段与生命周期，只保留空壳。
    /// </summary>
    public class StatsTest : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField]
        private CharacterStatsController _playercontroller;
        [SerializeField]
        private CharacterStatsController _enemycontroller;
        private CharacterStats _playerstats;
        private CharacterStats _enemystats;


        private void Start()
        {
            _playerstats = _playercontroller.Stats;
            _enemystats = _enemycontroller.Stats;
            if (_playerstats == null || _enemystats == null)
            {
                return;
            }

            _playerstats.HealthChanged += OnHealthChanged;
            _playerstats.ManaChanged += OnManaChanged;
            _enemystats.HealthChanged += OnHealthChanged;
            _enemystats.ManaChanged += OnManaChanged;

            Debug.Log($"[Test] 初始 HP：{_playerstats.CurrentHP} / {_playerstats.MaxHP}");
            _playerstats.TakeDamage(30);   // 70
            _playerstats.Heal(10);         // 80
            _playerstats.Heal(9999);       // 上限 100
            _playerstats.TakeDamage(0);    // 忽略
            _playerstats.TakeDamage(9999); // 0
            Debug.Log($"[Test] 玩家受伤后 HP：{_playerstats.CurrentHP}");

            _enemystats.TakeDamage(40);
            _enemystats.TakeDamage(9999); // 0

            Debug.Log($"[Test] 敌人受伤后 HP：{_enemystats.CurrentHP}");

            _playerstats.UseMana(20);      // 30
            bool ok = _playerstats.UseMana(9999);
            Debug.Log($"[Test] 大额消耗是否成功：{ok}");
        }

        private void OnDestroy()
        {
            if (_enemystats == null)
            {
                return;
            }
            _playerstats.HealthChanged -= OnHealthChanged;
            _playerstats.ManaChanged -= OnManaChanged;
            _enemystats.HealthChanged -= OnHealthChanged;
            _enemystats.ManaChanged -= OnManaChanged;
        }

        private void OnHealthChanged(int current, int max)
        {
            Debug.Log($"[Stats] HP：{current} / {max}");
        }

        private void OnManaChanged(int current, int max)
        {
            Debug.Log($"[Stats] MP：{current} / {max}");
        }
#endif
    }
}
