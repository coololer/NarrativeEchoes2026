using UnityEngine;
using UnityEngine.InputSystem;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 存档界面的常驻开关入口，挂在始终激活的对象上。
    /// 按 Tab 打开或关闭存档面板；面板默认隐藏，由这里负责唤出。
    /// </summary>
    public class SaveMenuToggle : MonoBehaviour
    {
        [SerializeField] private GameObject _saveMenuPanel;

        private void Update()
        {
            if (_saveMenuPanel == null)
                return;

            if (Keyboard.current == null)
                return;

            if (!Keyboard.current.tabKey.wasPressedThisFrame)
                return;

            _saveMenuPanel.SetActive(!_saveMenuPanel.activeSelf);
        }
    }
}
