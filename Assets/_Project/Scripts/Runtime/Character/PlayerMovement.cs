using NarrativeEchoes.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NarrativeEchoes.Character
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        [SerializeField]
        private float _moveSpeed = 5f;
        [SerializeField]
        private float _gravity = -20f;
        [SerializeField]
        private float _rotationSpeed = 12f;
        [SerializeField]
        private Transform _cameraTransform;

        private CharacterController _characterController;
        private Vector3 _verticalVelocity;

        // 对话期间、功能窗口打开期间都锁输入，重力仍然生效，避免角色悬空
        private bool _inputLocked;
        private bool _windowLocked;

        void Awake()
        {
            _characterController = GetComponent<CharacterController>();
        }

        private void OnEnable()
        {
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
        // Update is called once per frame
        void Update()
        {
            HandleMovement();
        }
        /// <summary>
        /// 从存档恢复玩家的位置与朝向。
        /// 在 CharacterController 禁用期间直接修改 Transform，
        /// 避免控制器把这次位移当成碰撞移动而覆盖；同时清空竖直速度。
        /// </summary>
        public void ApplyLoadedTransform(Vector3 position, float rotationY)
        {
            if (_characterController == null)
            {
                _characterController = GetComponent<CharacterController>();
            }

            bool wasEnabled =
                _characterController != null && _characterController.enabled;

            if (wasEnabled)
            {
                _characterController.enabled = false;
            }

            transform.SetPositionAndRotation(
                position,
                Quaternion.Euler(0f, rotationY, 0f));

            _verticalVelocity = Vector3.zero;

            if (wasEnabled)
            {
                _characterController.enabled = true;
            }
        }
        void HandleMovement()
        {
            Vector2 input = Vector2.zero;
            if(!_inputLocked && !_windowLocked && Keyboard.current!=null)
            {
                if(Keyboard.current.wKey.isPressed)
                {
                    input.y += 1;
                }
                if(Keyboard.current.sKey.isPressed)
                {
                    input.y -= 1;
                }
                if(Keyboard.current.aKey.isPressed)
                {
                    input.x -= 1;
                }
                if(Keyboard.current.dKey.isPressed)
                {
                    input.x += 1;
                }
            }
            Vector3 forward=_cameraTransform!= null ? _cameraTransform.forward : Vector3.forward;
            Vector3 right= _cameraTransform != null ? _cameraTransform.right : Vector3.right;
            forward.y = 0;
            right.y = 0;
            right.Normalize();
            forward.Normalize();
            Vector3 direction = (forward * input.y + right * input.x).normalized;

            if (direction != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, _rotationSpeed * 60f * Time.deltaTime);
            }

            Vector3 horizontalMove = direction * _moveSpeed;
            if(_characterController.isGrounded && _verticalVelocity.y<0f)
            {
                _verticalVelocity.y = -2f;
            }
            _verticalVelocity.y += _gravity * Time.deltaTime;
            Vector3 finalMove = horizontalMove + _verticalVelocity;
            _characterController.Move(finalMove * Time.deltaTime);
        }
    }
}
