using NarrativeEchoes.Character;
using NarrativeEchoes.Inventory;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NarrativeEchoes.DebugTools
{
    /// <summary>
    /// 运行时手动验收组件：按 1 使用生命药水、按 2 使用魔力药水。
    /// 仅编辑器与开发构建生效：Release 构建剥离字段与生命周期，只保留空壳避免场景引用变成 Missing。
    /// </summary>
    public class ConsumableTestInput : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [SerializeField]
        private InventoryManager _inventory;

        [SerializeField]
        private CharacterStatsController _statsController;

        [SerializeField]
        private ItemData _healthPotion;

        [SerializeField]
        private ItemData _manaPotion;

        private void OnEnable()
        {
            // 手测时最常见的问题是「满血按药没反应」，这里把前置条件先讲清楚
            Debug.Log("[使用] 已就绪：先按 H 掉血 / 按 M 掉蓝，再按 1 喝生命药水、按 2 喝魔力药水");
        }

        private void Update()
        {
            if (Keyboard.current == null || _inventory == null)
                return;

            // 主键盘数字与小键盘数字都接受，避免笔记本 / 外接键盘按了没反应
            if (Keyboard.current.digit1Key.wasPressedThisFrame ||
                Keyboard.current.numpad1Key.wasPressedThisFrame)
                Use(_healthPotion);

            if (Keyboard.current.digit2Key.wasPressedThisFrame ||
                Keyboard.current.numpad2Key.wasPressedThisFrame)
                Use(_manaPotion);
        }

        private void Use(ItemData data)
        {
            if (data == null)
            {
                Debug.LogWarning("[使用] 未配置物品资产", this);
                return;
            }

            bool used = _inventory.UseConsumable(data);

            CharacterStats stats = _statsController != null
                ? _statsController.Stats
                : null;
            string state = stats != null
                ? $"HP {stats.CurrentHP}/{stats.MaxHP}  " +
                  $"MP {stats.CurrentMP}/{stats.MaxMP}"
                : "属性不可用";
            int remain = _inventory.GetItemCount(data.ItemId);

            if (used)
            {
                Debug.Log($"[使用] {data.DisplayName} 生效，剩余 {remain}，{state}");
            }
            else
            {
                // 具体原因已由 InventoryManager 打出，这里补一条带剩余数量与当前属性的快照
                Debug.LogWarning(
                    $"[使用] {data.DisplayName} 未生效，剩余 {remain}，{state}");
            }
        }
#endif
    }
}
