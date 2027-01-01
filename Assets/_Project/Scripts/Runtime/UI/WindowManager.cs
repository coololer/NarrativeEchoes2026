using NarrativeEchoes.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 功能窗口统一入口：背包(I)、任务(J)、存档(Tab) 互斥开关，ESC 关闭最上层。
    /// 只负责面板显隐、互斥与快捷键，不读写任何游戏数据；
    /// 对话进行中、战斗中或战斗结算界面未关闭时拒绝打开。
    /// 面板整体显隐变化时发布 UIWindowStateChangedEvent，玩家移动与交互检测据此暂停输入。
    /// 本组件所在对象必须常开：隐藏它会连带失效快捷键与输入锁恢复。
    /// </summary>
    public class WindowManager : MonoBehaviour
    {
        [Header("面板")]
        [SerializeField]
        private GameObject _inventoryPanel;

        [SerializeField]
        private GameObject _questPanel;

        [SerializeField]
        private GameObject _saveMenuPanel;

        [SerializeField]
        [Tooltip("结局摘要面板根节点（仅正式场景接线，沙盒可为空）")]
        private GameObject _endingSummaryPanel;

        [SerializeField]
        private SaveMenuPresenter _saveMenuPresenter;

        [Header("开关按钮")]
        [SerializeField]
        private Button _inventoryButton;

        [SerializeField]
        private Button _questButton;

        [SerializeField]
        private Button _saveButton;

        [SerializeField]
        private Button _inventoryCloseButton;

        [SerializeField]
        private Button _questCloseButton;

        [Header("忙碌判定")]
        [SerializeField]
        [Tooltip("战斗输入呈现层：战斗进行中不允许打开功能窗口")]
        private BattleInputPresenter _battlePresenter;

        [SerializeField]
        [Tooltip("战斗界面根节点：结算界面仍显示时同样不允许打开功能窗口")]
        private GameObject _combatRoot;

        private bool _dialogueOpen;
        private bool _lastAnyWindowOpen;
        private bool _endingSequenceActive;

        /// <summary>当前是否有功能窗口或结局流程占用输入。</summary>
        public bool IsAnyWindowOpen =>
            _endingSequenceActive ||
            IsWindowOpen(_endingSummaryPanel) ||
            IsWindowOpen(_inventoryPanel) ||
            IsWindowOpen(_questPanel) ||
            IsWindowOpen(_saveMenuPanel);

        /// <summary>当前是否处于结局流程（演出或结局摘要面板）中。</summary>
        public bool IsEndingSequenceActive => _endingSequenceActive;

        private void OnEnable()
        {
            EventBus.Subscribe<DialogueOpenedEvent>(OnDialogueOpened);
            EventBus.Subscribe<DialogueClosedEvent>(OnDialogueClosed);
            EventBus.Subscribe<DialogueAbortedEvent>(OnDialogueAborted);
            EventBus.Subscribe<BattleStartedEvent>(OnBattleStarted);

            if (_inventoryButton != null)
                _inventoryButton.onClick.AddListener(ToggleInventory);
            if (_questButton != null)
                _questButton.onClick.AddListener(ToggleQuest);
            if (_saveButton != null)
                _saveButton.onClick.AddListener(ToggleSave);
            if (_inventoryCloseButton != null)
                _inventoryCloseButton.onClick.AddListener(CloseInventory);
            if (_questCloseButton != null)
                _questCloseButton.onClick.AddListener(CloseQuest);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<DialogueOpenedEvent>(OnDialogueOpened);
            EventBus.Unsubscribe<DialogueClosedEvent>(OnDialogueClosed);
            EventBus.Unsubscribe<DialogueAbortedEvent>(OnDialogueAborted);
            EventBus.Unsubscribe<BattleStartedEvent>(OnBattleStarted);

            if (_inventoryButton != null)
                _inventoryButton.onClick.RemoveListener(ToggleInventory);
            if (_questButton != null)
                _questButton.onClick.RemoveListener(ToggleQuest);
            if (_saveButton != null)
                _saveButton.onClick.RemoveListener(ToggleSave);
            if (_inventoryCloseButton != null)
                _inventoryCloseButton.onClick.RemoveListener(CloseInventory);
            if (_questCloseButton != null)
                _questCloseButton.onClick.RemoveListener(CloseQuest);

            // 结局流程锁随组件停用一并解除，避免残留锁状态
            _endingSequenceActive = false;

            // 组件被禁用时若仍锁着输入，补发一次解锁，避免玩家永久无法移动
            if (_lastAnyWindowOpen)
            {
                _lastAnyWindowOpen = false;
                EventBus.Raise(new UIWindowStateChangedEvent(false));
            }
        }

        private void Update()
        {
            if (Keyboard.current != null)
            {
                if (Keyboard.current.iKey.wasPressedThisFrame)
                    ToggleInventory();
                if (Keyboard.current.jKey.wasPressedThisFrame)
                    ToggleQuest();
                if (Keyboard.current.tabKey.wasPressedThisFrame)
                    ToggleSave();
                if (Keyboard.current.escapeKey.wasPressedThisFrame)
                    HandleEscape();
            }

            // 面板也可能被自身关闭按钮（如存档的返回按钮）直接隐藏，
            // 这里每帧核对一次真实状态，避免锁输入标志与实际显隐脱节
            SyncWindowState();
        }

        /// <summary>打开或关闭背包。已打开时再按一次关闭。</summary>
        public void ToggleInventory()
        {
            if (IsWindowOpen(_inventoryPanel))
            {
                CloseInventory();
                return;
            }
            if (!CanOpenWindow())
                return;
            SetActiveWindow(_inventoryPanel);
        }

        /// <summary>打开或关闭任务。已打开时再按一次关闭。</summary>
        public void ToggleQuest()
        {
            if (IsWindowOpen(_questPanel))
            {
                CloseQuest();
                return;
            }
            if (!CanOpenWindow())
                return;
            SetActiveWindow(_questPanel);
        }

        /// <summary>打开或关闭存档。已打开时再按一次关闭。</summary>
        public void ToggleSave()
        {
            if (IsWindowOpen(_saveMenuPanel))
            {
                CloseSave();
                return;
            }
            if (!CanOpenWindow())
                return;
            SetActiveWindow(_saveMenuPanel);
        }

        private void CloseInventory()
        {
            SetPanelActive(_inventoryPanel, false);
            SyncWindowState();
        }

        private void CloseQuest()
        {
            SetPanelActive(_questPanel, false);
            SyncWindowState();
        }

        private void CloseSave()
        {
            if (_saveMenuPresenter != null)
            {
                // 走 Presenter 的关闭入口，确保待确认的读档/删除操作一并取消
                _saveMenuPresenter.Close();
            }
            else
            {
                SetPanelActive(_saveMenuPanel, false);
            }
            SyncWindowState();
        }

        /// <summary>
        /// ESC 分层处理：存档确认弹窗打开时先取消确认，否则关闭当前窗口。
        /// AI 对话面板的 ESC 由 AIInputPresenter 独立处理并发布 DialogueAbortedEvent；
        /// 对话打开期间 IsAnyWindowOpen 为 false（打开时功能窗口已被收起且被禁止再开），
        /// 因此这里直接返回，不会与对话面板争抢同一次 ESC。
        /// </summary>
        private void HandleEscape()
        {
            // 结局流程期间 ESC 不关闭摘要面板也不解除输入锁，
            // 必须通过「继续探索」统一恢复相机与输入状态
            if (_endingSequenceActive || IsWindowOpen(_endingSummaryPanel))
                return;

            if (!IsAnyWindowOpen)
                return;

            if (IsWindowOpen(_saveMenuPanel) &&
                _saveMenuPresenter != null &&
                _saveMenuPresenter.IsConfirmationOpen)
            {
                _saveMenuPresenter.CancelPendingConfirmation();
                return;
            }

            CloseAllWindows();
        }

        private void CloseAllWindows()
        {
            SetPanelActive(_inventoryPanel, false);
            SetPanelActive(_questPanel, false);
            SetPanelActive(_saveMenuPanel, false);
            SyncWindowState();
        }

        /// <summary>
        /// 启用或解除结局流程锁。锁期间复用 UIWindowStateChangedEvent 输入锁，
        /// 并拒绝通过快捷键或按钮打开背包、任务、存档窗口。
        /// </summary>
        public void SetEndingSequenceActive(bool active)
        {
            _endingSequenceActive = active;
            SyncWindowState();
        }

        /// <summary>
        /// 显示结局摘要面板：先收起背包、任务、存档，再激活结局面板并立即同步输入锁。
        /// 面板为空（旧沙盒场景）时安全无操作。
        /// </summary>
        public void ShowEndingSummaryPanel()
        {
            SetPanelActive(_inventoryPanel, false);
            SetPanelActive(_questPanel, false);

            if (_saveMenuPresenter != null)
            {
                // 走 Presenter 的关闭入口，确保待确认操作一并取消
                _saveMenuPresenter.Close();
            }
            else
            {
                SetPanelActive(_saveMenuPanel, false);
            }

            SetPanelActive(_endingSummaryPanel, true);
            SyncWindowState();
        }

        /// <summary>
        /// 隐藏结局摘要面板并立即同步输入锁；不解除结局流程锁，
        /// 流程锁由调用方通过 SetEndingSequenceActive(false) 统一释放。
        /// </summary>
        public void HideEndingSummaryPanel()
        {
            SetPanelActive(_endingSummaryPanel, false);
            SyncWindowState();
        }

        /// <summary>同一时刻只允许一个功能窗口：先全部收起，再打开目标面板。</summary>
        private void SetActiveWindow(GameObject target)
        {
            SetPanelActive(_inventoryPanel, ReferenceEquals(target, _inventoryPanel));
            SetPanelActive(_questPanel, ReferenceEquals(target, _questPanel));
            SetPanelActive(_saveMenuPanel, ReferenceEquals(target, _saveMenuPanel));
            SyncWindowState();
        }

        private bool CanOpenWindow()
        {
            if (_endingSequenceActive || IsWindowOpen(_endingSummaryPanel))
                return false;
            if (_dialogueOpen)
                return false;
            if (_battlePresenter != null && _battlePresenter.IsBattleActive)
                return false;
            if (_combatRoot != null && _combatRoot.activeSelf)
                return false;
            return true;
        }

        private static void SetPanelActive(GameObject panel, bool active)
        {
            if (panel != null && panel.activeSelf != active)
                panel.SetActive(active);
        }

        private static bool IsWindowOpen(GameObject panel)
        {
            return panel != null && panel.activeSelf;
        }

        /// <summary>比较真实显隐与上次广播的状态，只在变化时发一次事件。</summary>
        private void SyncWindowState()
        {
            bool anyOpen = IsAnyWindowOpen;
            if (anyOpen == _lastAnyWindowOpen)
                return;

            _lastAnyWindowOpen = anyOpen;
            EventBus.Raise(new UIWindowStateChangedEvent(anyOpen));
        }

        private void OnDialogueOpened(DialogueOpenedEvent evt)
        {
            _dialogueOpen = true;
            // 对话开始时收起功能窗口，避免对话框与背包/任务面板叠在一起
            CloseAllWindows();
        }

        private void OnDialogueClosed(DialogueClosedEvent evt)
        {
            _dialogueOpen = false;
        }

        private void OnDialogueAborted(DialogueAbortedEvent evt)
        {
            _dialogueOpen = false;
        }

        private void OnBattleStarted(BattleStartedEvent evt)
        {
            CloseAllWindows();
        }
    }
}
