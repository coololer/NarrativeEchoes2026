using NarrativeEchoes.Interaction;
using UnityEngine;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 世界中的战斗入口：靠近测试敌人按 E 请求 BattleInputPresenter 开战。
    /// 只负责提示短语与转发，不直接改战斗状态；是否可开战由 Presenter 判定。
    /// </summary>
    public class BattleTriggerInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField]
        [Tooltip("战斗宿主上的 BattleInputPresenter，必须挂在常开对象上")]
        private BattleInputPresenter _battlePresenter;

        [SerializeField]
        private string _enemyName = "测试敌人";

        private string _prompt;

        private void Awake()
        {
            string name = string.IsNullOrWhiteSpace(_enemyName) ? "敌人" : _enemyName;
            _prompt = "挑战" + name;
        }

        public string InteractionPrompt => _prompt;

        public void Interact()
        {
            if (_battlePresenter == null)
            {
                Debug.LogError("[战斗入口] 未绑定 BattleInputPresenter", this);
                return;
            }

            if (!_battlePresenter.TryStartBattleFromWorld(_enemyName))
            {
                Debug.Log("[战斗入口] 当前无法开始战斗（战斗中或战斗界面尚未关闭）", this);
            }
        }
    }
}
