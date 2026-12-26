using TMPro;
using UnityEngine;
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

        private const int SlotCount = 3;

        [Header("Dependencies")]
        [SerializeField] private SaveLoadCoordinator coordinator;

        [Header("Slot Views")]
        [SerializeField]
        private SaveSlotView[] slotViews =
            new SaveSlotView[SlotCount];

        [Header("Action Buttons")]
        [SerializeField] private Button saveButton;
        [SerializeField] private Button loadButton;
        [SerializeField] private Button deleteButton;
        [SerializeField] private Button refreshButton;

        [Header("Feedback")]
        [SerializeField] private TMP_Text messageText;

        [Header("Confirmation")]
        [SerializeField] private GameObject confirmationPanel;
        [SerializeField] private TMP_Text confirmationText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;

        private readonly SaveSlotInfo[] _slotInfos =
            new SaveSlotInfo[SlotCount];

        private int _selectedSlot;
        private PendingAction _pendingAction;

        private void Awake()
        {
            if (saveButton != null)
                saveButton.onClick.AddListener(HandleSave);

            if (loadButton != null)
                loadButton.onClick.AddListener(HandleLoad);

            if (deleteButton != null)
                deleteButton.onClick.AddListener(HandleDelete);

            if (refreshButton != null)
                refreshButton.onClick.AddListener(RefreshSlots);

            if (confirmButton != null)
                confirmButton.onClick.AddListener(HandleConfirm);

            if (cancelButton != null)
                cancelButton.onClick.AddListener(CancelConfirmation);

            if (confirmationPanel != null)
                confirmationPanel.SetActive(false);
        }

        private void OnEnable()
        {
            SubscribeSlotViews();
            RefreshSlots();
        }

        private void OnDisable()
        {
            UnsubscribeSlotViews();
            CancelConfirmation();
        }

        private void OnDestroy()
        {
            if (saveButton != null)
                saveButton.onClick.RemoveListener(HandleSave);

            if (loadButton != null)
                loadButton.onClick.RemoveListener(HandleLoad);

            if (deleteButton != null)
                deleteButton.onClick.RemoveListener(HandleDelete);

            if (refreshButton != null)
                refreshButton.onClick.RemoveListener(RefreshSlots);

            if (confirmButton != null)
                confirmButton.onClick.RemoveListener(HandleConfirm);

            if (cancelButton != null)
                cancelButton.onClick.RemoveListener(CancelConfirmation);
        }

        private void SubscribeSlotViews()
        {
            if (slotViews == null)
                return;

            foreach (SaveSlotView view in slotViews)
            {
                if (view != null)
                    view.OnSelected += HandleSlotSelected;
            }
        }

        private void UnsubscribeSlotViews()
        {
            if (slotViews == null)
                return;

            foreach (SaveSlotView view in slotViews)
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
            if (coordinator == null)
            {
                SetMessage("未配置 SaveLoadCoordinator。");
                UpdateActionButtons();
                return;
            }

            for (int i = 0; i < SlotCount; i++)
            {
                int slot = i + 1;
                SaveSlotInfo info = coordinator.GetSlotInfo(slot);

                _slotInfos[i] = info;

                if (slotViews != null &&
                    i < slotViews.Length &&
                    slotViews[i] != null)
                {
                    slotViews[i].SetInfo(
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
            _pendingAction = action;

            if (confirmationText != null)
                confirmationText.text = message;

            if (confirmationPanel != null)
                confirmationPanel.SetActive(true);
            else
                SetMessage("未配置确认面板，操作已取消。");
        }

        private void HandleConfirm()
        {
            PendingAction action = _pendingAction;
            _pendingAction = PendingAction.None;

            if (confirmationPanel != null)
                confirmationPanel.SetActive(false);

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

            if (confirmationPanel != null)
                confirmationPanel.SetActive(false);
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

            if (!coordinator.TrySave(_selectedSlot, out string error))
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

            if (!coordinator.TryLoad(_selectedSlot, out string error))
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

            if (!coordinator.TryDelete(_selectedSlot, out string error))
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

            if (coordinator == null)
            {
                SetMessage("未配置 SaveLoadCoordinator。");
                return false;
            }

            if (_selectedSlot < 1 || _selectedSlot > SlotCount)
            {
                SetMessage("请先选择一个存档槽位。");
                return false;
            }

            info = coordinator.GetSlotInfo(_selectedSlot);
            _slotInfos[_selectedSlot - 1] = info;

            if (slotViews != null &&
                _selectedSlot - 1 < slotViews.Length &&
                slotViews[_selectedSlot - 1] != null)
            {
                slotViews[_selectedSlot - 1].SetInfo(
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

            if (saveButton != null)
                saveButton.interactable =
                    hasSelection && (!hasSave || isValid);

            if (loadButton != null)
                loadButton.interactable =
                    hasSelection && hasSave && isValid;

            if (deleteButton != null)
                deleteButton.interactable =
                    hasSelection && hasSave;
        }

        private void SetMessage(string message)
        {
            if (messageText != null)
                messageText.text = message;

            Debug.Log($"[SaveMenuPresenter] {message}", this);
        }
    }
}