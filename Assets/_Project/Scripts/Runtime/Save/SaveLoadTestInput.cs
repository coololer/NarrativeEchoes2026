using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using NarrativeEchoes.Character;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Narrative;
using NarrativeEchoes.Quest;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace NarrativeEchoes.Save
{
    /// <summary>
    /// W7D47 临时 Play 手测入口（验收结束后删除，不进入正式存档 UI）。
    /// 自动查找场景里的存档协调器与各系统，无需在 Inspector 接线。
    /// F5 保存槽位 1，F6 读取槽位 1，F7 打印当前状态，F8 删除槽位 1，
    /// F9 让剧情变量 guard_trust +1（场景里暂无写入剧情变量的玩法入口时使用）。
    /// </summary>
    public class SaveLoadTestInput : MonoBehaviour
    {
        private const int TestSlot = 1;
        private const string TestVariableKey = "guard_trust";

        private SaveLoadCoordinator _coordinator;
        private CharacterStatsController _statsController;
        private PlayerMovement _playerMovement;
        private InventoryManager _inventoryManager;
        private QuestManager _questManager;
        private NarrativePresenter _narrativePresenter;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            GameObject host = new GameObject("SaveLoadTestInput (Temp)");
            host.AddComponent<SaveLoadTestInput>();
        }

        private void Awake()
        {
            CollectSceneReferences();

            if (_coordinator == null)
            {
                Debug.LogWarning(
                    "[存档测试] 场景中没有找到 SaveLoadCoordinator，按键不会生效。");
                return;
            }

            Debug.Log(
                "[存档测试] 已就绪：F5 保存槽位1 / F6 读取槽位1 / " +
                "F7 打印状态 / F8 删除槽位1 / F9 剧情变量+1");
        }

        private void Start()
        {
            LogCurrentState("进入 Play 初始状态");
        }

        private void Update()
        {
            if (Keyboard.current == null)
                return;

            if (Keyboard.current.f5Key.wasPressedThisFrame)
                HandleSave();
            else if (Keyboard.current.f6Key.wasPressedThisFrame)
                HandleLoad();
            else if (Keyboard.current.f7Key.wasPressedThisFrame)
                LogCurrentState("手动打印当前状态");
            else if (Keyboard.current.f8Key.wasPressedThisFrame)
                HandleDelete();
            else if (Keyboard.current.f9Key.wasPressedThisFrame)
                HandleAddStoryVariable();
        }

        private void CollectSceneReferences()
        {
            GameObject[] roots =
                SceneManager.GetActiveScene().GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];

                if (_coordinator == null)
                {
                    _coordinator =
                        root.GetComponentInChildren<SaveLoadCoordinator>(true);
                }

                if (_statsController == null)
                {
                    _statsController =
                        root.GetComponentInChildren<CharacterStatsController>(true);
                }

                if (_playerMovement == null)
                {
                    _playerMovement =
                        root.GetComponentInChildren<PlayerMovement>(true);
                }

                if (_inventoryManager == null)
                {
                    _inventoryManager =
                        root.GetComponentInChildren<InventoryManager>(true);
                }

                if (_questManager == null)
                {
                    _questManager =
                        root.GetComponentInChildren<QuestManager>(true);
                }

                if (_narrativePresenter == null)
                {
                    _narrativePresenter =
                        root.GetComponentInChildren<NarrativePresenter>(true);
                }
            }
        }

        private void HandleSave()
        {
            if (_coordinator == null)
            {
                Debug.LogWarning("[存档测试] 缺少 SaveLoadCoordinator，无法保存。");
                return;
            }

            bool success = _coordinator.TrySave(TestSlot, out string error);

            if (success)
            {
                string path = Path.Combine(
                    Application.persistentDataPath,
                    "Saves",
                    $"slot_{TestSlot:00}.json");

                Debug.Log(
                    $"[存档测试] 保存槽位 {TestSlot} 成功；" +
                    $"文件存在：{File.Exists(path)}；路径：{path}");
            }
            else
            {
                Debug.LogWarning(
                    $"[存档测试] 保存槽位 {TestSlot} 失败：{error}");
            }

            LogCurrentState(success ? "保存后状态" : "保存失败后状态");
        }

        private void HandleLoad()
        {
            if (_coordinator == null)
            {
                Debug.LogWarning("[存档测试] 缺少 SaveLoadCoordinator，无法读取。");
                return;
            }

            bool success = _coordinator.TryLoad(TestSlot, out string error);

            if (success)
            {
                Debug.Log($"[存档测试] 读取槽位 {TestSlot} 成功");
            }
            else
            {
                Debug.LogWarning(
                    $"[存档测试] 读取槽位 {TestSlot} 失败：{error}");
            }

            LogCurrentState(success ? "读取后状态" : "读取失败后状态");
        }

        private void HandleDelete()
        {
            if (_coordinator == null)
            {
                Debug.LogWarning("[存档测试] 缺少 SaveLoadCoordinator，无法删除。");
                return;
            }

            bool success = _coordinator.TryDelete(TestSlot, out string error);

            if (success)
            {
                Debug.Log($"[存档测试] 删除槽位 {TestSlot} 成功");
            }
            else
            {
                Debug.LogWarning(
                    $"[存档测试] 删除槽位 {TestSlot} 失败：{error}");
            }
        }

        private void HandleAddStoryVariable()
        {
            GameContext context = _narrativePresenter != null
                ? _narrativePresenter.GetOrCreateGameContext()
                : null;

            if (context == null)
            {
                Debug.LogWarning("[存档测试] 无法取得 GameContext，不能修改剧情变量。");
                return;
            }

            context.TryGetStoryVariable(TestVariableKey, out int current);
            int next = current + 1;
            context.SetStoryVariable(TestVariableKey, next);

            Debug.Log($"[存档测试] 设置剧情变量 {TestVariableKey} = {next}");
            LogCurrentState("修改剧情变量后状态");
        }

        private void LogCurrentState(string title)
        {
            StringBuilder builder = new StringBuilder(256);
            builder.Append("[存档测试][").Append(title).AppendLine("]");

            CharacterStats stats =
                _statsController != null ? _statsController.Stats : null;

            if (stats != null)
            {
                builder.Append("  HP ").Append(stats.CurrentHP)
                    .Append('/').Append(stats.MaxHP)
                    .Append("  MP ").Append(stats.CurrentMP)
                    .Append('/').Append(stats.MaxMP)
                    .Append("  修正：");

                AppendModifiers(builder, stats.Modifiers);
                builder.AppendLine();
            }
            else
            {
                builder.AppendLine("  角色属性不可用");
            }

            if (_playerMovement != null)
            {
                Vector3 position = _playerMovement.transform.position;
                builder.Append("  位置 (")
                    .Append(position.x.ToString("F2", CultureInfo.InvariantCulture))
                    .Append(", ")
                    .Append(position.y.ToString("F2", CultureInfo.InvariantCulture))
                    .Append(", ")
                    .Append(position.z.ToString("F2", CultureInfo.InvariantCulture))
                    .Append(")  朝向Y ")
                    .Append(_playerMovement.transform.eulerAngles.y.ToString(
                        "F1", CultureInfo.InvariantCulture))
                    .AppendLine();
            }

            if (_inventoryManager != null)
            {
                IReadOnlyList<InventorySlot> slots = _inventoryManager.Slots;
                builder.Append("  背包（容量 ")
                    .Append(_inventoryManager.Capacity)
                    .Append("，已用 ").Append(slots.Count).Append("）：");

                if (slots.Count == 0)
                {
                    builder.Append("空");
                }
                else
                {
                    for (int i = 0; i < slots.Count; i++)
                    {
                        if (i > 0) builder.Append(" | ");
                        builder.Append('[').Append(i).Append("] ")
                            .Append(slots[i].ItemId)
                            .Append(" x").Append(slots[i].Amount);
                    }
                }

                builder.AppendLine();
            }

            if (_questManager != null)
            {
                int questCount = 0;

                foreach (QuestRuntime runtime in _questManager.Quests)
                {
                    questCount++;

                    builder.Append("  任务 ")
                        .Append(runtime.Data.QuestId)
                        .Append(" 状态 ").Append(runtime.State)
                        .Append("  目标：");

                    for (int i = 0; i < runtime.Objectives.Count; i++)
                    {
                        if (i > 0) builder.Append("，");
                        QuestObjectiveRuntime objective = runtime.Objectives[i];
                        builder.Append(objective.Data.ObjectiveId)
                            .Append(' ')
                            .Append(objective.CurrentAmount)
                            .Append('/').Append(objective.RequiredAmount);
                    }

                    builder.Append("  奖励：");

                    for (int i = 0; i < runtime.Rewards.Count; i++)
                    {
                        if (i > 0) builder.Append("，");
                        QuestRewardRuntime reward = runtime.Rewards[i];
                        builder.Append(reward.Data.ItemId)
                            .Append(' ')
                            .Append(reward.GrantedAmount)
                            .Append('/').Append(reward.RequiredAmount);
                    }

                    builder.AppendLine();
                }

                if (questCount == 0)
                {
                    builder.AppendLine("  任务：无");
                }
            }

            GameContext context = _narrativePresenter != null
                ? _narrativePresenter.GetOrCreateGameContext()
                : null;

            if (context != null)
            {
                builder.Append("  剧情变量：");

                if (context.StoryVariables.Count == 0)
                {
                    builder.Append("无");
                }
                else
                {
                    int index = 0;

                    foreach (KeyValuePair<string, int> pair
                        in context.StoryVariables)
                    {
                        if (index > 0) builder.Append("，");
                        builder.Append(pair.Key).Append('=').Append(pair.Value);
                        index++;
                    }
                }

                builder.AppendLine();
            }

            Debug.Log(builder.ToString());
        }

        private static void AppendModifiers(
            StringBuilder builder,
            IReadOnlyList<StatModifier> modifiers)
        {
            if (modifiers == null || modifiers.Count == 0)
            {
                builder.Append("无");
                return;
            }

            for (int i = 0; i < modifiers.Count; i++)
            {
                if (i > 0) builder.Append("，");
                StatModifier modifier = modifiers[i];

                if (modifier == null)
                {
                    builder.Append("<null>");
                    continue;
                }

                builder.Append(modifier.ModifierId)
                    .Append('(').Append(modifier.StatType)
                    .Append('/').Append(modifier.ModifierType)
                    .Append('/').Append(modifier.Value.ToString(
                        CultureInfo.InvariantCulture)).Append(')');
            }
        }
    }
}
