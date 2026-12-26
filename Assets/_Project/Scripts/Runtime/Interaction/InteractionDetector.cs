using NarrativeEchoes.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NarrativeEchoes.Interaction
{
    /// <summary>
    /// 交互检测器。
    /// </summary>
    public class InteractionDetector : MonoBehaviour
    {
        [SerializeField]
        private float _interactRange = 2.5f;
        [SerializeField]
        private LayerMask _interactableLayer;
        private IInteractable _currentTarget;

        // 对话进行中暂停检测，否则提示文本会浮在对话框上方
        private bool _dialogueOpen;

        // 功能窗口打开期间暂停检测与 E 键交互，避免在背包/存档界面里误触发世界交互
        private bool _windowOpen;

        // 战斗全程（含结算界面）暂停世界交互，离开战斗后恢复
        private bool _battleOpen;

        private void OnEnable()
        {
            EventBus.Subscribe<DialogueOpenedEvent>(OnDialogueOpened);
            EventBus.Subscribe<DialogueClosedEvent>(OnDialogueClosed);
            EventBus.Subscribe<DialogueAbortedEvent>(OnDialogueAborted);
            EventBus.Subscribe<UIWindowStateChangedEvent>(OnWindowStateChanged);
            EventBus.Subscribe<BattleStartedEvent>(OnBattleStarted);
            EventBus.Subscribe<BattleExitedEvent>(OnBattleExited);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<DialogueOpenedEvent>(OnDialogueOpened);
            EventBus.Unsubscribe<DialogueClosedEvent>(OnDialogueClosed);
            EventBus.Unsubscribe<DialogueAbortedEvent>(OnDialogueAborted);
            EventBus.Unsubscribe<UIWindowStateChangedEvent>(OnWindowStateChanged);
            EventBus.Unsubscribe<BattleStartedEvent>(OnBattleStarted);
            EventBus.Unsubscribe<BattleExitedEvent>(OnBattleExited);
        }

        private void OnWindowStateChanged(UIWindowStateChangedEvent evt)
        {
            _windowOpen = evt.IsAnyOpen;
            if (_windowOpen)
            {
                // 窗口打开时清掉目标并收起提示；关闭后下一帧重新检测
                _currentTarget = null;
                EventBus.Raise(new InteractTargetChangedEvent(null));
            }
            else
            {
                _currentTarget = null;
            }
        }

        private void OnBattleStarted(BattleStartedEvent evt)
        {
            _battleOpen = true;
            _currentTarget = null;
            EventBus.Raise(new InteractTargetChangedEvent(null));
        }

        private void OnBattleExited(BattleExitedEvent evt)
        {
            _battleOpen = false;
            _currentTarget = null;
        }

        private void OnDialogueOpened(DialogueOpenedEvent evt)
        {
            _dialogueOpen = true;
            _currentTarget = null;
            EventBus.Raise(new InteractTargetChangedEvent(null));
        }

        private void OnDialogueClosed(DialogueClosedEvent evt)
        {
            // 置空后下一帧重新检测，目标未变也能重新弹出提示
            _dialogueOpen = false;
            _currentTarget = null;
        }
        private void OnDialogueAborted(DialogueAbortedEvent evt)
        {
            _dialogueOpen = false;
            _currentTarget = null;
        }
        // Update is called once per frame
        void Update()
        {
            if (_dialogueOpen || _windowOpen || _battleOpen)
            {
                return;
            }

            DetectTarget();

            if (Keyboard.current!=null&&Keyboard.current.eKey.wasPressedThisFrame)
            {
                TryInteract();
            }   
        }

        private void DetectTarget()
        {
            IInteractable previous = _currentTarget;
            _currentTarget = null;

            Collider[] hits = Physics.OverlapSphere(transform.position, _interactRange, _interactableLayer);

            float nearestSqr = float.MaxValue;
            for (int i = 0; i < hits.Length; i++)
            {
                IInteractable candidate = hits[i].GetComponentInParent<IInteractable>();
                if (candidate == null)
                {
                    continue;   // 该碰撞体没有实现接口，跳过而不是放弃整轮检测
                }

                float sqr = (hits[i].transform.position - transform.position).sqrMagnitude;
                if (sqr < nearestSqr)
                {
                    nearestSqr = sqr;
                    _currentTarget = candidate;
                }
            }

            if (!ReferenceEquals(previous, _currentTarget))
            {
                EventBus.Raise(new InteractTargetChangedEvent(
                    _currentTarget != null ? _currentTarget.InteractionPrompt : null));
            }
        }


        private void TryInteract()
        {
            if (_currentTarget == null)
            {
                return;
            }
            _currentTarget.Interact();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _interactRange);
        }
    }
}
