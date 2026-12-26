using NarrativeEchoes.Character;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 文字版 HUD：显示 HP / MP。订阅 CharacterStats 的局部事件，
    /// 进入场景时先主动渲染一次，否则属性未变化前两行文本一直是空的。
    /// 可选绑定血条/蓝条填充图（Image.fillAmount），未绑定时只显示文字。
    /// </summary>
    public class CharacterStatsUI : MonoBehaviour
    {
        [SerializeField]
        private CharacterStatsController _statscontroller;

        [SerializeField]
        private TMP_Text _hpText;

        [SerializeField]
        private TMP_Text _mpText;

        [SerializeField]
        [Tooltip("HP 条填充图，Image 类型需为 Filled/Horizontal；可留空")]
        private Image _hpFill;

        [SerializeField]
        [Tooltip("MP 条填充图，Image 类型需为 Filled/Horizontal；可留空")]
        private Image _mpFill;

        private CharacterStats _stats;

        private void OnEnable()
        {
            if (_statscontroller == null)
            {
                Debug.LogError("[属性UI] 未绑定 CharacterStatsController", this);
                return;
            }

            // Stats 是惰性属性，这里取到的一定是已创建好的实例
            _stats = _statscontroller.Stats;
            if (_stats == null)
                return;

            _stats.HealthChanged += OnHealthChanged;
            _stats.ManaChanged += OnManaChanged;

            // 首帧渲染：事件只在数值变化时触发，属性满值时不会来通知
            RenderHealth(_stats.CurrentHP, _stats.MaxHP);
            RenderMana(_stats.CurrentMP, _stats.MaxMP);
        }

        private void OnDisable()
        {
            if (_stats == null)
                return;
            _stats.HealthChanged -= OnHealthChanged;
            _stats.ManaChanged -= OnManaChanged;
        }

        private void OnHealthChanged(int currentHP, int maxHP)
        {
            RenderHealth(currentHP, maxHP);
        }

        private void OnManaChanged(int currentMP, int maxMP)
        {
            RenderMana(currentMP, maxMP);
        }

        private void RenderHealth(int currentHP, int maxHP)
        {
            if (_hpFill != null)
                _hpFill.fillAmount = maxHP > 0 ? Mathf.Clamp01((float)currentHP / maxHP) : 0f;

            if (_hpText == null)
            {
                Debug.LogError("[属性UI] 未绑定 HP 文本", this);
                return;
            }
            _hpText.text = $"HP：{currentHP} / {maxHP}";
        }

        private void RenderMana(int currentMP, int maxMP)
        {
            if (_mpFill != null)
                _mpFill.fillAmount = maxMP > 0 ? Mathf.Clamp01((float)currentMP / maxMP) : 0f;

            if (_mpText == null)
            {
                Debug.LogError("[属性UI] 未绑定 MP 文本", this);
                return;
            }
            _mpText.text = $"MP：{currentMP} / {maxMP}";
        }
    }
}
