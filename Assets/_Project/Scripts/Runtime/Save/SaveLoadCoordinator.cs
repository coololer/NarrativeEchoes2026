using System;
using System.Collections.Generic;
using NarrativeEchoes.Character;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Narrative;
using NarrativeEchoes.Quest;
using UnityEngine;
using NarrativeEchoes.UI;

namespace NarrativeEchoes.Save
{
    /// <summary>
    /// 场景级存档协调器。
    /// 负责安全点检查、数据采集、完整校验和运行时状态恢复。
    /// SaveManager 本身只负责 JSON 文件读写。
    /// </summary>
    public class SaveLoadCoordinator : MonoBehaviour
    {
        [Header("角色系统")]
        [SerializeField] private CharacterStatsController _statsController;
        [SerializeField] private PlayerMovement _playerMovement;

        [Header("游戏系统")]
        [SerializeField] private InventoryManager _inventoryManager;
        [SerializeField] private QuestManager _questManager;

        [Header("场景协调组件")]
        [SerializeField] private NarrativePresenter _narrativePresenter;
        [SerializeField] private BattleInputPresenter _battleInputPresenter;

        private SaveManager _saveManager;
        private bool _isBusy;

        private void Awake()
        {
            _saveManager = new SaveManager();
        }

        /// <summary>
        /// 保存当前游戏状态。
        /// 仅允许在非战斗、非叙事执行状态下保存。
        /// </summary>
        public bool TrySave(int slot, out string error)
        {
            error = null;

            if (_isBusy)
                return Fail("存档系统正在执行其他操作。", out error);

            // 损坏或版本不兼容的旧存档保留原文件，禁止覆盖以保留恢复或排查的可能。
            SaveSlotInfo existing = GetSlotInfo(slot);

            if (existing.HasSave && !existing.IsValid)
            {
                return Fail(
                    $"槽位 {slot} 存在无法读取的存档，拒绝覆盖：{existing.ErrorMessage}",
                    out error);
            }

            if (!ValidateReferences(out error))
                return false;

            if (!IsSafeSavePoint(out error))
                return false;

            _isBusy = true;

            try
            {
                GameContext context =
                    _narrativePresenter.GetOrCreateGameContext();

                if (context == null)
                    return Fail("无法取得 GameContext。", out error);

                CharacterStats stats = _statsController.Stats;

                if (stats == null)
                    return Fail("无法取得角色属性。", out error);

                SaveData data = new SaveData
                {
                    PlayerData = SaveDataCollector.CapturePlayer(
                        stats,
                        _playerMovement.transform),

                    InventoryData = SaveDataCollector.CaptureInventory(
                        _inventoryManager),

                    QuestData = SaveDataCollector.CaptureQuests(
                        _questManager),

                    NarrativeData = SaveDataCollector.CaptureNarrative(
                        context)
                };

                _saveManager.Save(slot, data);
                return true;
            }
            catch (Exception exception)
            {
                return Fail(
                    $"保存失败：{exception.Message}",
                    out error);
            }
            finally
            {
                _isBusy = false;
            }
        }

        /// <summary>
        /// 加载指定槽位。
        /// 先完成所有数据校验和 Prepare，再统一 Apply。
        /// </summary>
        public bool TryLoad(int slot, out string error)
        {
            error = null;

            if (_isBusy)
                return Fail("存档系统正在执行其他操作。", out error);

            if (!ValidateReferences(out error))
                return false;

            if (!IsSafeSavePoint(out error))
                return false;

            _isBusy = true;

            try
            {
                // 第一阶段：读取并验证存档文件。
                SaveData data = _saveManager.Load(slot);

                if (!ValidateSaveData(data, out error))
                    return false;

                GameContext context =
                    _narrativePresenter.GetOrCreateGameContext();

                if (context == null)
                    return Fail("无法取得 GameContext。", out error);

                CharacterStats stats = _statsController.Stats;

                if (stats == null)
                    return Fail("无法取得角色属性。", out error);

                // 第二阶段：将 DTO 转换成运行时属性修正。
                if (!TryBuildModifiers(
                    data.PlayerData.Modifiers,
                    out List<StatModifier> modifiers,
                    out error))
                {
                    return false;
                }

                // 第三阶段：Prepare。
                // 此阶段只验证和构建临时状态，不修改当前游戏。
                if (!stats.TryPrepareRestore(
                    data.PlayerData.CurrentHP,
                    data.PlayerData.CurrentMP,
                    modifiers,
                    out CharacterStats.PreparedRestoreState preparedStats,
                    out error))
                {
                    return false;
                }

                if (!_inventoryManager.TryPrepareRestore(
                    data.InventoryData,
                    out InventoryManager.PreparedRestoreState preparedInventory,
                    out error))
                {
                    return false;
                }

                if (!_questManager.TryPrepareRestore(
                    data.QuestData,
                    out QuestManager.PreparedRestoreState preparedQuests,
                    out error))
                {
                    return false;
                }

                if (!context.TryPrepareRestoreStoryVariables(
                    data.NarrativeData.Variables,
                    out GameContext.PreparedRestoreState preparedNarrative,
                    out error))
                {
                    return false;
                }

                // 第四阶段：Apply。
                // 所有系统都已通过 Prepare，下面不再进行数据解析。
                stats.ApplyPreparedRestore(
                    preparedStats,
                    notify: false);

                _inventoryManager.ApplyPreparedRestore(
                    preparedInventory);

                _questManager.ApplyPreparedRestore(
                    preparedQuests);

                context.ApplyPreparedRestore(
                    preparedNarrative);

                _playerMovement.ApplyLoadedTransform(
                    new Vector3(
                        data.PlayerData.PositionX,
                        data.PlayerData.PositionY,
                        data.PlayerData.PositionZ),
                    data.PlayerData.RotationY);

                // 第五阶段：全部状态恢复完成后，再通知观察者刷新。
                // 背包只发 InventoryChangedEvent（重绘 UI），不发物品获得/移除事件。
                stats.NotifyPreparedRestore(preparedStats);
                _inventoryManager.NotifyPreparedRestore(preparedInventory);
                _questManager.NotifyPreparedRestore(preparedQuests);

                return true;
            }
            catch (Exception exception)
            {
                return Fail(
                    $"读取或恢复失败：{exception.Message}",
                    out error);
            }
            finally
            {
                _isBusy = false;
            }
        }

        /// <summary>
        /// 删除指定槽位的存档。
        /// </summary>
        public bool TryDelete(int slot, out string error)
        {
            error = null;

            if (_isBusy)
                return Fail("存档系统正在执行其他操作。", out error);

            _isBusy = true;

            try
            {
                _saveManager.Delete(slot);
                return true;
            }
            catch (Exception exception)
            {
                return Fail(
                    $"删除存档失败：{exception.Message}",
                    out error);
            }
            finally
            {
                _isBusy = false;
            }
        }
        /// <summary>
        /// 查询槽位摘要，供存档 UI 刷新列表使用。
        /// 只读取文件，不修改游戏运行时状态。
        /// </summary>
        public SaveSlotInfo GetSlotInfo(int slot)
        {
            SaveSlotInfo info = new SaveSlotInfo
            {
                SlotIndex = slot,
                HasSave = false,
                IsValid = false,
                SaveTimeText = string.Empty,
                ErrorMessage = string.Empty
            };

            bool hasSave = false;

            try
            {
                if (slot < 1 || slot > SaveManager.SlotCount)
                {
                    info.ErrorMessage = "存档槽位无效。";
                    return info;
                }

                if (_saveManager == null)
                    _saveManager = new SaveManager();

                if (!_saveManager.Exists(slot))
                    return info;

                // 文件存在即视为槽位已有存档；后续解析或版本校验失败都走 catch。
                hasSave = true;
                info.HasSave = true;

                SaveData data = _saveManager.Load(slot);

                if (data == null)
                {
                    info.ErrorMessage = "存档数据为空。";
                    return info;
                }

                // 摘要与 TryLoad 复用同一套 DTO 完整性校验，避免界面显示可读但实际读取失败。
                if (!ValidateSaveData(data, out string validationError))
                {
                    info.ErrorMessage = validationError;
                    return info;
                }

                if (string.IsNullOrWhiteSpace(data.SaveTimeUtc))
                {
                    info.ErrorMessage = "存档时间信息缺失。";
                    return info;
                }

                if (!DateTime.TryParse(
                    data.SaveTimeUtc,
                    System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.RoundtripKind,
                    out DateTime saveTime))
                {
                    info.ErrorMessage = "存档时间格式无效。";
                    return info;
                }

                info.IsValid = true;
                info.SaveTimeText = saveTime.ToLocalTime().ToString(
                    "yyyy-MM-dd HH:mm",
                    System.Globalization.CultureInfo.InvariantCulture);

                // 地点与肖像只是把已有坐标换个说法展示，不改变存档内容
                SaveLocationCatalog.Describe(
                    data.PlayerData.PositionX,
                    data.PlayerData.PositionZ,
                    out string locationText,
                    out string portraitId);
                info.LocationText = locationText;
                info.PortraitId = portraitId;

                return info;
            }
            catch (Exception exception)
            {
                // 只有确认文件存在时才保留 HasSave，避免越界等异常被误报成已有存档。
                info.HasSave = hasSave;
                info.IsValid = false;
                info.ErrorMessage = exception.Message;

                return info;
            }
        }

        /// <summary>
        /// 检查场景引用是否完整。
        /// </summary>
        private bool ValidateReferences(out string error)
        {
            error = null;

            if (_statsController == null)
                return Fail("未配置 CharacterStatsController。", out error);

            if (_playerMovement == null)
                return Fail("未配置 PlayerMovement。", out error);

            if (_inventoryManager == null)
                return Fail("未配置 InventoryManager。", out error);

            if (_questManager == null)
                return Fail("未配置 QuestManager。", out error);

            if (_narrativePresenter == null)
                return Fail("未配置 NarrativePresenter。", out error);

            // BattleInputPresenter 是可选依赖：
            // 没有战斗组件的探索场景不应因此无法保存；为空时按「不在战斗中」处理。
            if (_saveManager == null)
                _saveManager = new SaveManager();

            return true;
        }

        /// <summary>
        /// 只允许在探索等安全状态下保存或读取。
        /// </summary>
        private bool IsSafeSavePoint(out string error)
        {
            error = null;

            if (_battleInputPresenter != null &&
                _battleInputPresenter.IsBattleActive)
                return Fail("当前处于战斗中，不能保存或读取。", out error);

            if (_narrativePresenter.IsNarrativeActive)
                return Fail("当前有叙事正在执行，不能保存或读取。", out error);

            return true;
        }

        /// <summary>
        /// 检查存档根对象及所有必要数据。
        /// </summary>
        private static bool ValidateSaveData(
            SaveData data,
            out string error)
        {
            error = null;

            if (data == null)
                return Fail("存档数据为空。", out error);

            if (data.SaveVersion != SaveData.CurrentVersion)
                return Fail("存档版本不兼容。", out error);

            if (data.PlayerData == null)
                return Fail("存档缺少角色数据。", out error);

            if (data.InventoryData == null)
                return Fail("存档缺少背包数据。", out error);

            if (data.QuestData == null)
                return Fail("存档缺少任务数据。", out error);

            if (data.NarrativeData == null)
                return Fail("存档缺少剧情数据。", out error);

            if (data.PlayerData.Modifiers == null)
                return Fail("角色属性修正列表为空引用。", out error);

            if (data.InventoryData.Slots == null)
                return Fail("背包格位列表为空引用。", out error);

            if (data.QuestData.Quests == null)
                return Fail("任务列表为空引用。", out error);

            if (data.NarrativeData.Variables == null)
                return Fail("剧情变量列表为空引用。", out error);

            if (!IsFinite(data.PlayerData.PositionX) ||
                !IsFinite(data.PlayerData.PositionY) ||
                !IsFinite(data.PlayerData.PositionZ) ||
                !IsFinite(data.PlayerData.RotationY))
            {
                return Fail("存档中的玩家位置或朝向不是有效数值。", out error);
            }

            return true;
        }

        /// <summary>
        /// 将 DTO 中的枚举整数转换为运行时 StatModifier。
        /// </summary>
        private static bool TryBuildModifiers(
            IReadOnlyList<StatModifierSaveData> savedModifiers,
            out List<StatModifier> modifiers,
            out string error)
        {
            modifiers = new List<StatModifier>();
            error = null;

            if (savedModifiers == null)
                return Fail("属性修正列表为空。", out error);

            for (int i = 0; i < savedModifiers.Count; i++)
            {
                StatModifierSaveData saved = savedModifiers[i];

                if (saved == null)
                    return Fail($"第 {i} 条属性修正为空。", out error);

                if (string.IsNullOrWhiteSpace(saved.ModifierId))
                    return Fail($"第 {i} 条属性修正缺少 ModifierId。", out error);

                if (!Enum.IsDefined(typeof(StatType), saved.StatType))
                    return Fail($"属性修正 {saved.ModifierId} 的 StatType 无效。", out error);

                if (!Enum.IsDefined(typeof(ModifierType), saved.ModifierType))
                    return Fail($"属性修正 {saved.ModifierId} 的 ModifierType 无效。", out error);

                modifiers.Add(new StatModifier(
                    saved.ModifierId,
                    (StatType)saved.StatType,
                    (ModifierType)saved.ModifierType,
                    saved.Value));
            }

            return true;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) &&
                   !float.IsInfinity(value);
        }

        private static bool Fail(string message, out string error)
        {
            error = message;
            return false;
        }
    }
}