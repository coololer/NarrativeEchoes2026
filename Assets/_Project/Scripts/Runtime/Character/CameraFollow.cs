using NarrativeEchoes.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 第三人称环绕跟随相机。构图与手感移植自教程《花间旅伴》的 ValleyThirdPerson：
    /// 绕角色上身（身高 75%）环绕，默认距离 4.8、俯仰 17°，按住右键拖动旋转、滚轮缩放，
    /// 后摆路径被遮挡时自动拉近。对话与功能窗口打开期间只跟随、不接收旋转与缩放输入。
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        private const float DefaultDistance = 4.8f;
        private const float NearDistance = 2.65f;
        private const float FarDistance = 8.4f;
        private const float DefaultPitch = 17f;
        private const float MinPitch = -10f;
        private const float MaxPitch = 65f;
        private const float CameraRadius = 0.22f;
        private const float MouseYaw = 2.35f;
        private const float MousePitch = 2.05f;
        private const float ZoomFactor = 0.88f;
        private const float MinClearance = 0.33f;
        private const float ClearancePadding = 0.10f;
        private const float AimSharpness = 28f;
        private const float PivotSmoothTime = 0.11f;
        private const float ZoomSmoothTime = 0.15f;
        private const float ClearanceSmoothTime = 0.24f;
        // 对应教程所用旧输入轴 Mouse X / Mouse Y 的灵敏度（每像素 0.1）
        private const float LegacyMouseAxisScale = 0.1f;
        private const float ScrollNotch = 120f;

        [SerializeField]
        private Transform _target;

        [SerializeField]
        private LayerMask _collisionMask = 1;

        [SerializeField]
        private float _fieldOfView = 49f;

        private Camera _camera;
        private float _yaw;
        private float _pitch = DefaultPitch;
        private float _targetYaw;
        private float _targetPitch = DefaultPitch;
        private float _zoom = DefaultDistance;
        private float _targetZoom = DefaultDistance;
        private float _zoomVelocity;
        private float _clearance = FarDistance;
        private float _clearanceVelocity;
        private float _pivotHeight;
        private float _pivotVelocity;
        private bool _snapCamera = true;
        private bool _inputLocked;
        private bool _windowLocked;
        private readonly RaycastHit[] _castHits = new RaycastHit[8];
        private readonly Collider[] _blockingColliders = new Collider[16];

        private void OnEnable()
        {
            _camera = GetComponent<Camera>();
            _snapCamera = true;
            ApplyFieldOfView();

            EventBus.Subscribe<DialogueOpenedEvent>(OnDialogueOpened);
            EventBus.Subscribe<DialogueClosedEvent>(OnDialogueClosed);
            EventBus.Subscribe<DialogueAbortedEvent>(OnDialogueAborted);
            EventBus.Subscribe<UIWindowStateChangedEvent>(OnWindowStateChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<DialogueOpenedEvent>(OnDialogueOpened);
            EventBus.Unsubscribe<DialogueClosedEvent>(OnDialogueClosed);
            EventBus.Unsubscribe<DialogueAbortedEvent>(OnDialogueAborted);
            EventBus.Unsubscribe<UIWindowStateChangedEvent>(OnWindowStateChanged);
        }

        private void OnWindowStateChanged(UIWindowStateChangedEvent evt)
        {
            _windowLocked = evt.IsAnyOpen;
        }

        private void OnDialogueOpened(DialogueOpenedEvent evt)
        {
            _inputLocked = true;
        }

        private void OnDialogueClosed(DialogueClosedEvent evt)
        {
            _inputLocked = false;
        }

        private void OnDialogueAborted(DialogueAbortedEvent evt)
        {
            _inputLocked = false;
        }

        private void ApplyFieldOfView()
        {
            if (_camera != null && _fieldOfView > 0f)
            {
                _camera.fieldOfView = _fieldOfView;
            }
        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                return;
            }

            if (!_inputLocked && !_windowLocked)
            {
                ReadOrbitInput();
            }

            FrameCamera(Time.deltaTime, out Vector3 eye, out Vector3 look);
            transform.SetPositionAndRotation(
                eye,
                Quaternion.LookRotation(look - eye, Vector3.up));
        }

        private void ReadOrbitInput()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue() * LegacyMouseAxisScale;
                _targetYaw = Mathf.Repeat(
                    _targetYaw + delta.x * MouseYaw,
                    360f);
                _targetPitch = Mathf.Clamp(
                    _targetPitch - delta.y * MousePitch,
                    MinPitch,
                    MaxPitch);
            }

            float scroll = NormalizeScroll(mouse.scroll.ReadValue().y);
            if (Mathf.Abs(scroll) > 0.001f)
            {
                _targetZoom = Mathf.Clamp(
                    _targetZoom * Mathf.Pow(
                        ZoomFactor,
                        Mathf.Clamp(scroll, -4f, 4f)),
                    NearDistance,
                    FarDistance);
            }
        }

        private static float NormalizeScroll(float raw)
        {
            // Windows 每格滚轮为 120，部分平台直接给 1
            return Mathf.Abs(raw) > 1f ? raw / ScrollNotch : raw;
        }

        private void FrameCamera(
            float deltaTime,
            out Vector3 eye,
            out Vector3 look)
        {
            float dt = Mathf.Clamp(deltaTime, 0f, 0.05f);
            Vector3 pivot = _target.position;

            if (_snapCamera)
            {
                _yaw = _targetYaw;
                _pitch = _targetPitch;
                _zoom = _targetZoom;
                _zoomVelocity = 0f;
                _clearanceVelocity = 0f;
                _pivotVelocity = 0f;
                _pivotHeight = pivot.y;
            }
            else if (dt > 0f)
            {
                float aimBlend = 1f - Mathf.Exp(-AimSharpness * dt);
                _yaw = Mathf.LerpAngle(_yaw, _targetYaw, aimBlend);
                _pitch = Mathf.Lerp(_pitch, _targetPitch, aimBlend);
                _zoom = Mathf.SmoothDamp(
                    _zoom,
                    _targetZoom,
                    ref _zoomVelocity,
                    ZoomSmoothTime,
                    Mathf.Infinity,
                    dt);
                _pivotHeight = Mathf.SmoothDamp(
                    _pivotHeight,
                    pivot.y,
                    ref _pivotVelocity,
                    PivotSmoothTime,
                    Mathf.Infinity,
                    dt);
            }

            look = new Vector3(pivot.x, _pivotHeight, pivot.z);
            Vector3 boom = Quaternion.Euler(_pitch, _yaw, 0f) * Vector3.back;
            float available = ClearDistance(look, boom, FarDistance);

            if (_snapCamera || available < _clearance)
            {
                _clearance = available;
                _clearanceVelocity = 0f;
            }
            else if (dt > 0f)
            {
                _clearance = Mathf.SmoothDamp(
                    _clearance,
                    available,
                    ref _clearanceVelocity,
                    ClearanceSmoothTime,
                    Mathf.Infinity,
                    dt);
            }

            _snapCamera = false;
            eye = look + boom * Mathf.Min(_zoom, _clearance);
        }

        private float ClearDistance(
            Vector3 pivot,
            Vector3 boom,
            float desired)
        {
            if (TryCastObstacle(pivot, boom, desired, out float hitDistance))
            {
                desired = Mathf.Max(
                    MinClearance,
                    hitDistance - ClearancePadding);
            }

            if (!IsBlocked(pivot + boom * desired))
            {
                return desired;
            }

            float clear = MinClearance;
            float blocked = desired;

            for (int i = 0; i < 6; i++)
            {
                float middle = (clear + blocked) * 0.5f;

                if (IsBlocked(pivot + boom * middle))
                {
                    blocked = middle;
                }
                else
                {
                    clear = middle;
                }
            }

            return clear;
        }

        private bool TryCastObstacle(
            Vector3 origin,
            Vector3 direction,
            float distance,
            out float hitDistance)
        {
            hitDistance = float.MaxValue;
            bool found = false;
            int count = Physics.SphereCastNonAlloc(
                origin,
                CameraRadius,
                direction,
                _castHits,
                distance,
                _collisionMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                if (IsFollowedCollider(_castHits[i].collider))
                {
                    continue;
                }

                found = true;

                if (_castHits[i].distance < hitDistance)
                {
                    hitDistance = _castHits[i].distance;
                }
            }

            return found;
        }

        private bool IsBlocked(Vector3 point)
        {
            int count = Physics.OverlapSphereNonAlloc(
                point,
                CameraRadius,
                _blockingColliders,
                _collisionMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                if (!IsFollowedCollider(_blockingColliders[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsFollowedCollider(Collider other)
        {
            return _target != null &&
                other != null &&
                other.transform.root == _target.root;
        }
    }
}
