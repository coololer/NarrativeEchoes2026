using UnityEngine;

namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 用轻量的部件动画表现提灯人的移动、待机与灯火呼吸，
    /// 不改变角色控制、碰撞或任何战斗数据。
    /// </summary>
    public sealed class LanternPuppetVisual : MonoBehaviour
    {
        [SerializeField]
        private Transform _bodyRoot;

        [SerializeField]
        private Transform _lanternPivot;

        [SerializeField]
        private Light _lanternLight;

        [SerializeField]
        private float _lightIntensity = 1.6f;

        private Vector3 _bodyBasePosition;
        private Vector3 _lanternBaseEuler;
        private Vector3 _lastWorldPosition;
        private float _motionBlend;
        private float _phase = 0.7f;

        private void Awake()
        {
            if (_bodyRoot != null)
            {
                _bodyBasePosition = _bodyRoot.localPosition;
            }

            if (_lanternPivot != null)
            {
                _lanternBaseEuler = _lanternPivot.localEulerAngles;
            }
        }

        private void OnEnable()
        {
            _lastWorldPosition = transform.position;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;

            if (deltaTime <= 0f)
            {
                return;
            }

            Vector3 worldPosition = transform.position;
            Vector3 delta = worldPosition - _lastWorldPosition;
            _lastWorldPosition = worldPosition;

            float horizontalSpeed =
                new Vector2(delta.x, delta.z).magnitude / deltaTime;
            float targetBlend = Mathf.Clamp01(horizontalSpeed / 4.5f);
            _motionBlend = Mathf.MoveTowards(
                _motionBlend,
                targetBlend,
                deltaTime * 6f);
            _phase += Mathf.Lerp(2.2f, 9f, _motionBlend) * deltaTime;

            if (_bodyRoot != null)
            {
                float bob = Mathf.Sin(_phase) *
                    Mathf.Lerp(0.012f, 0.055f, _motionBlend);
                _bodyRoot.localPosition =
                    _bodyBasePosition + Vector3.up * bob;

                float lean = 5f * _motionBlend;
                float sway = Mathf.Sin(_phase * 0.5f) * 3f *
                    _motionBlend;
                _bodyRoot.localRotation = Quaternion.Euler(
                    lean,
                    0f,
                    sway);
            }

            if (_lanternPivot != null)
            {
                float swing = Mathf.Sin(_phase - 0.6f) *
                    Mathf.Lerp(3f, 18f, _motionBlend);
                _lanternPivot.localRotation =
                    Quaternion.Euler(_lanternBaseEuler) *
                    Quaternion.Euler(0f, 0f, swing);
            }

            if (_lanternLight != null)
            {
                _lanternLight.intensity = _lightIntensity +
                    Mathf.Sin(_phase * 0.65f) * 0.22f;
            }
        }

        private void OnDisable()
        {
            if (_bodyRoot != null)
            {
                _bodyRoot.localPosition = _bodyBasePosition;
                _bodyRoot.localRotation = Quaternion.identity;
            }

            if (_lanternPivot != null)
            {
                _lanternPivot.localEulerAngles = _lanternBaseEuler;
            }
        }
    }
}
