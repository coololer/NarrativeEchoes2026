using NarrativeEchoes.Character;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 文字版 HUD：显示 HP / MP。订阅 CharacterStats 的局部事件，
    /// 进入场景时先主动渲染一次，否则属性未变化前两行文本一直是空的。
    /// 可选绑定血条/蓝条填充图，支持两种填充方式，未绑定时只显示文字：
    /// ① Image 类型为 Filled 时写 fillAmount（原 HUDEnemy 用法）；
    /// ② Sliced / Simple 等类型时收放 RectTransform 的右锚点宽度——
    ///    九宫格边框得以保留，圆角胶囊不会被 Filled 拉伸变形。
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
        [Tooltip("HP 条填充图：Filled 类型用 fillAmount；Sliced/Simple 类型按锚点收放宽度；可留空")]
        private Image _hpFill;

        [SerializeField]
        [Tooltip("MP 条填充图：Filled 类型用 fillAmount；Sliced/Simple 类型按锚点收放宽度；可留空")]
        private Image _mpFill;

        private CharacterStats _stats;

        // 锚点驱动模式下记录满值时的右锚点，按比例收放时不丢失原始布局
        private float _hpFillFullAnchorMaxX = 1f;
        private float _mpFillFullAnchorMaxX = 1f;

        private void Awake()
        {
            _hpFillFullAnchorMaxX = CaptureFullAnchorMaxX(_hpFill);
            _mpFillFullAnchorMaxX = CaptureFullAnchorMaxX(_mpFill);
        }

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
            float ratio = maxHP > 0 ? Mathf.Clamp01((float)currentHP / maxHP) : 0f;
            ApplyFill(_hpFill, _hpFillFullAnchorMaxX, ratio);

            if (_hpText == null)
            {
                Debug.LogError("[属性UI] 未绑定 HP 文本", this);
                return;
            }
            _hpText.text = $"HP：{currentHP} / {maxHP}";
        }

        private void RenderMana(int currentMP, int maxMP)
        {
            float ratio = maxMP > 0 ? Mathf.Clamp01((float)currentMP / maxMP) : 0f;
            ApplyFill(_mpFill, _mpFillFullAnchorMaxX, ratio);

            if (_mpText == null)
            {
                Debug.LogError("[属性UI] 未绑定 MP 文本", this);
                return;
            }
            _mpText.text = $"MP：{currentMP} / {maxMP}";
        }

        /// <summary>
        /// 记录满值时的右锚点。Filled 类型或未绑定时返回 1，仅作占位。
        /// </summary>
        private static float CaptureFullAnchorMaxX(Image fill)
        {
            if (fill == null || fill.type == Image.Type.Filled || fill.rectTransform == null)
                return 1f;

            return fill.rectTransform.anchorMax.x;
        }

        /// <summary>
        /// 按 0~1 比例刷新填充图：Filled 类型写 fillAmount；其余类型收放右锚点宽度，
        /// 保留九宫格圆角。比例为 0 时隐藏填充图，避免零宽度残留细边。
        /// </summary>
        private static void ApplyFill(Image fill, float fullAnchorMaxX, float ratio)
        {
            if (fill == null)
                return;

            ratio = Mathf.Clamp01(ratio);
            if (fill.type == Image.Type.Filled)
            {
                fill.fillAmount = ratio;
                return;
            }

            RectTransform rect = fill.rectTransform;
            if (rect == null)
                return;

            Vector2 anchorMax = rect.anchorMax;
            anchorMax.x = Mathf.Lerp(rect.anchorMin.x, fullAnchorMaxX, ratio);
            rect.anchorMax = anchorMax;
            fill.enabled = ratio > 0f;
        }
    }
}
