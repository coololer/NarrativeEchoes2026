using UnityEngine;

namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 让记忆肖像像纸偶一样朝向镜头轻微呼吸、摇摆，
    /// 只驱动视觉子节点，不移动交互物或碰撞体。
    /// </summary>
    public sealed class PaperSpiritVisual : MonoBehaviour
    {
        [SerializeField]
        private Transform _cameraTransform;

        [SerializeField]
        private Transform _visualRoot;

        [SerializeField]
        private float _bobHeight = 0.045f;

        [SerializeField]
        private float _bobSpeed = 1.7f;

        [SerializeField]
        private float _phaseOffset;

        [SerializeField]
        private float _breathAmount = 0.018f;

        private Vector3 _baseLocalPosition;
        private Vector3 _baseScale;

        private void Awake()
        {
            if (_visualRoot != null)
            {
                _baseLocalPosition = _visualRoot.localPosition;
                _baseScale = _visualRoot.localScale;
            }
        }

        private void LateUpdate()
        {
            if (_visualRoot == null || _cameraTransform == null)
            {
                return;
            }

            Vector3 toCamera =
                _visualRoot.position - _cameraTransform.position;
            toCamera.y = 0f;

            if (toCamera.sqrMagnitude > 0.0001f)
            {
                _visualRoot.rotation = Quaternion.LookRotation(
                    toCamera.normalized,
                    Vector3.up);
            }

            float time = Time.time * _bobSpeed + _phaseOffset;
            _visualRoot.localPosition = _baseLocalPosition +
                Vector3.up * (Mathf.Sin(time) * _bobHeight);
            float breath = 1f +
                Mathf.Sin(time * 0.8f) * _breathAmount;
            _visualRoot.localScale =
                Vector3.Scale(_baseScale, new Vector3(breath, breath, 1f));
        }

        private void OnDisable()
        {
            if (_visualRoot != null)
            {
                _visualRoot.localPosition = _baseLocalPosition;
                _visualRoot.localScale = _baseScale;
            }
        }
    }
}
