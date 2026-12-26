using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using NarrativeEchoes.Save;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 管理三个存档槽位及保存、读取、删除交互。
    /// 不直接操作存档文件，所有操作交给 SaveLoadCoordinator。
    /// </summary>
    public class SaveMenuPresenter : MonoBehaviour
    {
        private enum PendingAction
        {
            None,
            Load,
            Overwrite,
            Delete
        }

        private const int SlotCount = SaveManager.SlotCount;

        [Header("Dependencies")]
        [FormerlySerializedAs("coordinator")]
        [SerializeField] private SaveLoadCoordinator _coordinator;

        [Header("Slot Views")]
        [FormerlySerializedAs("slotViews")]
        [SerializeField]
        private SaveSlotView[] _slotViews =
            new SaveSlotView[SlotCount];

        [Header("Action Buttons")]
        [FormerlySerializedAs("saveButton")]
        [SerializeField] private Button _saveButton;

        [FormerlySerializedAs("loadButton")]
        [SerializeField] private Button _loadButton;

        [FormerlySerializedAs("deleteButton")]
        [SerializeField] private Button _deleteButton;

        [FormerlySerializedAs("refreshButton")]
        [SerializeField] private Button _refreshButton;

        [Header("Close")]
        [SerializeField] private Button _backButton;

        [Header("Feedback")]
        [FormerlySerializedAs("messageText")]
        [SerializeField] private TMP_Text _messageText;

        [Header("Confirmation")]
        [FormerlySerializedAs("confirmationPanel")]
        [SerializeField] private GameObject _confirmationPanel;

        [FormerlySerializedAs("confirmationText")]
        [SerializeField] private TMP_Text _confirmationText;

        [FormerlySerializedAs("confirmButton")]
        [SerializeField] private Button _confirmButton;

        [FormerlySerializedAs("cancelButton")]
        [SerializeField] private Button _cancelButton;

        private readonly SaveSlotInfo[] _slotInfos =
            new SaveSlotInfo[SlotCount];

        private int _selectedSlot = 1;
        private PendingAction _pendingAction;

        private void Awake()
        {
            if (_saveButton != null)
                _saveButton.onClick.AddListener(HandleSave);

            if (_loadButton != null)
                _loadButton.onClick.AddListener(HandleLoad);

            if (_deleteButton != null)
                _deleteButton.onClick.AddListener(HandleDelete);

            if (_refreshButton != null)
                _refreshButton.onClick.AddListener(RefreshSlots);

            if (_backButton != null)
                _backButton.onClick.AddListener(Close);

            if (_confirmButton != null)
                _confirmButton.onClick.AddListener(HandleConfirm);

            if (_cancelButton != null)
                _cancelButton.onClick.AddListener(CancelConfirmation);

            if (_confirmationPanel != null)
                _confirmationPanel.SetActive(false);
        }

        private void OnEnable()
        {
            SubscribeSlotViews();
            RefreshSlots();

            if (_coordinator != null)
                SetMessage($"已选择存档槽位 {_selectedSlot}。");
        }

        private void OnDisable()
        {
            UnsubscribeSlotViews();
            CancelConfirmation();
        }

        private void OnDestroy()
        {
            if (_saveButton != null)
                _saveButton.onClick.RemoveListener(HandleSave);

            if (_loadButton != null)
                _loadButton.onClick.RemoveListener(HandleLoad);

            if (_deleteButton != null)
                _deleteButton.onClick.RemoveListener(HandleDelete);

            if (_refreshButton != null)
                _refreshButton.onClick.RemoveListener(RefreshSlots);

            if (_backButton != null)
                _backButton.onClick.RemoveListener(Close);

            if (_confirmButton != null)
                _confirmButton.onClick.RemoveListener(HandleConfirm);

            if (_cancelButton != null)
                _cancelButton.onClick.RemoveListener(CancelConfirmation);
        }

        /// <summary>
        /// 关闭存档界面并收起确认弹窗。
        /// </summary>
        public void Close()
        {
            CancelConfirmation();
            gameObject.SetActive(false);
        }

        /// <summary>确认弹窗是否正在显示，供窗口管理器分层处理 ESC。</summary>
        public bool IsConfirmationOpen =>
            _confirmationPanel != null && _confirmationPanel.activeSelf;

        /// <summary>取消当前待确认操作并收起确认弹窗，存档面板保持打开。</summary>
        public void CancelPendingConfirmation()
        {
            CancelConfirmation();
        }

        private void SubscribeSlotViews()
        {
            if (_slotViews == null)
                return;

            foreach (SaveSlotView view in _slotViews)
            {
                if (view != null)
                    view.OnSelected += HandleSlotSelected;
            }
        }

        private void UnsubscribeSlotViews()
        {
            if (_slotViews == null)
                return;

            foreach (SaveSlotView view in _slotViews)
            {
                if (view != null)
                    view.OnSelected -= HandleSlotSelected;
            }
        }

        /// <summary>
        /// 重新读取三个槽位的摘要信息。
        /// </summary>
        public void RefreshSlots()
        {
            if (_coordinator == null)
            {
                SetMessage("未配置 SaveLoadCoordinator。");
                UpdateActionButtons();
                return;
            }

            for (int i = 0; i < SlotCount; i++)
            {
                int slot = i + 1;
                SaveSlotInfo info = _coordinator.GetSlotInfo(slot);

                _slotInfos[i] = info;

                if (_slotViews != null &&
                    i < _slotViews.Length &&
                    _slotViews[i] != null)
                {
                    _slotViews[i].SetInfo(
                        info,
                        _selectedSlot == slot);
                }
            }

            UpdateActionButtons();
        }

        private void HandleSlotSelected(int slot)
        {
            if (slot < 1 || slot > SlotCount)
                return;

            _selectedSlot = slot;

            RefreshSlots();

            SaveSlotInfo info = _slotInfos[slot - 1];

            if (info != null &&
                info.HasSave &&
                !info.IsValid &&
                !string.IsNullOrEmpty(info.ErrorMessage))
            {
                SetMessage($"槽位 {slot} 的存档无法读取：{info.ErrorMessage}");
                return;
            }

            SetMessage($"已选择存档槽位 {slot}。");
        }

        private void HandleSave()
        {
            if (!TryGetSelectedInfo(out SaveSlotInfo info))
                return;

            if (info.HasSave && !info.IsValid)
            {
                SetMessage(
                    "该槽位的存档损坏或无法读取。为避免误覆盖，不能直接保存到此槽位。");
                return;
            }

            if (info.HasSave)
            {
                BeginConfirmation(
                    PendingAction.Overwrite,
                    $"确定覆盖存档槽位 {_selectedSlot} 吗？原有存档将被替换。");
                return;
            }

            ExecuteSave();
        }

        private void HandleLoad()
        {
            if (!TryGetSelectedInfo(out SaveSlotInfo info))
                return;

            if (!info.HasSave || !info.IsValid)
            {
                SetMessage("当前槽位没有可读取的有效存档。");
                return;
            }

            BeginConfirmation(
                PendingAction.Load,
                $"确定读取存档槽位 {_selectedSlot} 吗？当前游戏状态将被替换。");
        }

        private void HandleDelete()
        {
            if (!TryGetSelectedInfo(out SaveSlotInfo info))
                return;

            if (!info.HasSave)
            {
                SetMessage("当前槽位没有存档。");
                return;
            }

            BeginConfirmation(
                PendingAction.Delete,
                $"确定删除存档槽位 {_selectedSlot} 吗？此操作不可撤销。");
        }

        private void BeginConfirmation(
            PendingAction action,
            string message)
        {
            if (_confirmationPanel == null)
            {
                _pendingAction = PendingAction.None;
                SetMessage("未配置确认面板，操作已取消。");
                return;
            }

            _pendingAction = action;

            if (_confirmationText != null)
                _confirmationText.text = message;

            _confirmationPanel.SetActive(true);
        }

        private void HandleConfirm()
        {
            PendingAction action = _pendingAction;
            _pendingAction = PendingAction.None;

            if (_confirmationPanel != null)
                _confirmationPanel.SetActive(false);

            switch (action)
            {
                case PendingAction.Load:
                    ExecuteLoad();
                    break;

                case PendingAction.Overwrite:
                    ExecuteSave();
                    break;

                case PendingAction.Delete:
                    ExecuteDelete();
                    break;
            }
        }

        private void CancelConfirmation()
        {
            _pendingAction = PendingAction.None;

            if (_confirmationPanel != null)
                _confirmationPanel.SetActive(false);
        }

        private void ExecuteSave()
        {
            if (!TryGetSelectedInfo(out SaveSlotInfo info))
                return;

            // 再次检查，避免确认期间槽位状态发生变化。
            if (info.HasSave && !info.IsValid)
            {
                SetMessage("该存档已无法读取，拒绝覆盖。");
                return;
            }

            if (!_coordinator.TrySave(_selectedSlot, out string error))
            {
                SetMessage($"保存失败：{error}");
                return;
            }

            SetMessage($"存档槽位 {_selectedSlot} 保存成功。");
            RefreshSlots();
        }

        private void ExecuteLoad()
        {
            if (!TryGetSelectedInfo(out SaveSlotInfo info))
                return;

            if (!info.HasSave || !info.IsValid)
            {
                SetMessage("存档不存在或已损坏，无法读取。");
                return;
            }

            if (!_coordinator.TryLoad(_selectedSlot, out string error))
            {
                SetMessage($"读取失败：{error}");
                return;
            }

            SetMessage($"存档槽位 {_selectedSlot} 读取成功。");
            RefreshSlots();
        }

        private void ExecuteDelete()
        {
            if (!TryGetSelectedInfo(out SaveSlotInfo info))
                return;

            if (!info.HasSave)
            {
                SetMessage("该槽位已经没有存档。");
                return;
            }

            if (!_coordinator.TryDelete(_selectedSlot, out string error))
            {
                SetMessage($"删除失败：{error}");
                return;
            }

            SetMessage($"存档槽位 {_selectedSlot} 已删除。");
            RefreshSlots();
        }

        private bool TryGetSelectedInfo(out SaveSlotInfo info)
        {
            info = null;

            if (_coordinator == null)
            {
                SetMessage("未配置 SaveLoadCoordinator。");
                return false;
            }

            if (_selectedSlot < 1 || _selectedSlot > SlotCount)
            {
                SetMessage("请先选择一个存档槽位。");
                return false;
            }

            info = _coordinator.GetSlotInfo(_selectedSlot);
            _slotInfos[_selectedSlot - 1] = info;

            if (_slotViews != null &&
                _selectedSlot - 1 < _slotViews.Length &&
                _slotViews[_selectedSlot - 1] != null)
            {
                _slotViews[_selectedSlot - 1].SetInfo(
                    info,
                    true);
            }

            return info != null;
        }

        private void UpdateActionButtons()
        {
            bool hasSelection =
                _selectedSlot >= 1 &&
                _selectedSlot <= SlotCount;

            SaveSlotInfo info = hasSelection
                ? _slotInfos[_selectedSlot - 1]
                : null;

            bool hasSave = info != null && info.HasSave;
            bool isValid = info != null && info.IsValid;

            if (_saveButton != null)
                _saveButton.interactable =
                    hasSelection && (!hasSave || isValid);

            if (_loadButton != null)
                _loadButton.interactable =
                    hasSelection && hasSave && isValid;

            if (_deleteButton != null)
                _deleteButton.interactable =
                    hasSelection && hasSave;
        }

        private void SetMessage(string message)
        {
            if (_messageText != null)
                _messageText.text = message;

            Debug.Log($"[SaveMenuPresenter] {message}", this);
        }
    }
}
