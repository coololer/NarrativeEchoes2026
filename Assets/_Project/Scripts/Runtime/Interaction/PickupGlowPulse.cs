using UnityEngine;

namespace NarrativeEchoes.Interaction
{
    /// <summary>
    /// 拾取物的呼吸光效：让药水旁的点光源强度随时间轻微起伏。
    /// 只做表现，不改变物品数据、碰撞或拾取逻辑。
    /// </summary>
    public sealed class PickupGlowPulse : MonoBehaviour
    {
        [SerializeField]
        private Light _glowLight;

        [SerializeField]
        private float _minIntensity = 0.72f;

        [SerializeField]
        private float _maxIntensity = 1.3f;

        [SerializeField]
        private float _pulseSpeed = 1.7f;

        [Tooltip("各拾取物错开相位，避免整片药水同步闪烁")]
        [SerializeField]
        private float _phaseOffset = 0.35f;

        private void Update()
        {
            if (_glowLight == null)
            {
                return;
            }

            float wave =
                (Mathf.Sin((Time.time + _phaseOffset) * _pulseSpeed) + 1f) *
                0.5f;
            _glowLight.intensity =
                Mathf.Lerp(_minIntensity, _maxIntensity, wave);
        }

        private void OnDisable()
        {
            if (_glowLight != null)
            {
                _glowLight.intensity = _maxIntensity;
            }
        }
    }
}
