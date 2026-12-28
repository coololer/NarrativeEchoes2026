using UnityEngine;

namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 驱动主角的人形动画与提灯灯火：按水平移动速度切换待机、行走与奔跑，
    /// 只改变表现，不参与移动、碰撞或战斗逻辑。
    /// </summary>
    public sealed class CharacterRigVisual : MonoBehaviour
    {
        [SerializeField]
        private Animator _animator;

        [SerializeField]
        private Transform _lanternPivot;

        [SerializeField]
        private Light _lanternLight;

        [SerializeField]
        private float _lightIntensity = 1.6f;

        [SerializeField]
        private float _walkThreshold = 0.35f;

        [SerializeField]
        private float _runThreshold = 3.2f;

        [SerializeField]
        private float _fadeTime = 0.14f;

        private CharacterController _characterController;
        private int _idleHash;
        private int _walkHash;
        private int _runHash;
        private int _currentState;
        private Vector3 _lastWorldPosition;
        private float _motionBlend;
        private float _phase = 0.7f;

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _idleHash = Animator.StringToHash("Idle");
            _walkHash = Animator.StringToHash("Walk");
            _runHash = Animator.StringToHash("Run");
        }

        private void OnEnable()
        {
            _lastWorldPosition = transform.position;
            _currentState = _idleHash;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;

            if (deltaTime <= 0f)
            {
                return;
            }

            Vector3 worldPosition = transform.position;
            Vector3 velocity;

            if (_characterController != null)
            {
                velocity = _characterController.velocity;
            }
            else
            {
                velocity = (worldPosition - _lastWorldPosition) /
                    deltaTime;
            }

            _lastWorldPosition = worldPosition;

            float horizontalSpeed =
                new Vector2(velocity.x, velocity.z).magnitude;

            if (_animator != null &&
                _animator.runtimeAnimatorController != null)
            {
                int target = horizontalSpeed < _walkThreshold
                    ? _idleHash
                    : horizontalSpeed < _runThreshold
                        ? _walkHash
                        : _runHash;

                if (target != _currentState)
                {
                    _animator.CrossFadeInFixedTime(
                        target,
                        _fadeTime);
                    _currentState = target;
                }
            }

            _motionBlend = Mathf.MoveTowards(
                _motionBlend,
                Mathf.Clamp01(horizontalSpeed / 4.5f),
                deltaTime * 6f);

            if (_lanternLight != null)
            {
                _phase += deltaTime * 2.4f;
                _lanternLight.intensity = _lightIntensity +
                    Mathf.Sin(_phase) * 0.22f +
                    Mathf.Sin(_phase * 2.7f) * 0.05f;
            }
        }

        private void LateUpdate()
        {
            if (_lanternPivot == null)
            {
                return;
            }

            // 灯笼悬在手边，世界朝向保持竖直，只随移动幅度轻微摆动。
            float sway = Mathf.Sin(_phase * 0.8f) *
                Mathf.Lerp(2.5f, 9f, _motionBlend);
            _lanternPivot.rotation = Quaternion.Euler(
                sway * 0.6f,
                0f,
                sway);
        }

        private void OnDisable()
        {
            if (_lanternLight != null)
            {
                _lanternLight.intensity = _lightIntensity;
            }

            if (_lanternPivot != null)
            {
                _lanternPivot.rotation = Quaternion.identity;
            }
        }
    }
}
