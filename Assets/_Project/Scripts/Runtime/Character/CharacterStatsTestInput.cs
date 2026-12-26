using UnityEngine;
using UnityEngine.InputSystem;
using NarrativeEchoes.Inventory;

namespace NarrativeEchoes.Character
{
    /// <summary>
    /// 用于测试的角色属性输入组件。通过按键触发属性变化。
    /// </summary>
    public class CharacterStatsTestInput : MonoBehaviour
    {
        [SerializeField]
        private CharacterStatsController _statsController;

        private InventoryManager _inventoryManager;

        // Update is called once per frame
        void Update()
        {
            if(Keyboard.current==null || _statsController ==null || _statsController.Stats==null)
            {
                return;
            }
            CharacterStats stats=_statsController.Stats;

            // 手测键统一放在 F1–F4，把 H/J/M/K 让给玩法快捷键（尤其 J 已给任务面板）
            if (Keyboard.current.f1Key.wasPressedThisFrame)
            {
                if (stats.CurrentHP > 0)
                {
                    stats.TakeDamage(20);
                    Debug.Log($"[TestInput] TakeDamage(20) CurrentHP: {stats.CurrentHP}");
                    Debug.Log($"是否死亡 {stats.IsDead}");
                }
            }

            if(Keyboard.current.f2Key.wasPressedThisFrame)
            {
                //bool used = _inventoryManager.UseConsumable(data);
                stats.Heal(30);
                //Debug.Log($"[TestInput] Heal(30) CurrentHP: {stats.CurrentHP}");
            }
            if (Keyboard.current.f3Key.wasPressedThisFrame)
            {
                bool success = stats.UseMana(10);
                Debug.Log($"[TestInput] UseMana(10) success: {success}");
            }
            if (Keyboard.current.f4Key.wasPressedThisFrame)
            {
                //bool used = _inventoryManager.UseConsumable(data);
                stats.RestoreMana(20);
                //Debug .Log($"[TestInput] RestoreMana(20) CurrentMana: {stats.CurrentMP}");
            }
        }
    }
}
