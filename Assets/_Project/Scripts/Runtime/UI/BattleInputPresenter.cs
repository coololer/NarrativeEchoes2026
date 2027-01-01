using NarrativeEchoes.Character;
using NarrativeEchoes.Combat;
using NarrativeEchoes.Core;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 战斗UI表现层
    /// 负责接收UI操作并向BattleController发出请求。
    /// 战斗界面（BattlePanel 与 HUDEnemy）由 BattleStartedEvent / BattleEndedEvent 驱动显隐，
    /// 本组件所在对象必须常开：把它放进会被隐藏的视觉层会连带丢失事件订阅与按钮监听。
    /// </summary>
    public class BattleInputPresenter : MonoBehaviour
    {
        [Header("参战角色")]
        [SerializeField]
        private CharacterStatsController _playerStatsController;
        [SerializeField]
        private CharacterStatsController _enemyStatsController;
        [Header("战斗 UI")]
        [SerializeField]
        private TMP_Text _statusText;
        [SerializeField]
        private Button _targetButton;
        [SerializeField]
        private Button _attackButton;
        [Tooltip("战斗结束后可用：退出当前战斗并把双方恢复到满状态后重开")]
        [SerializeField]
        private Button _restartButton;
        [SerializeField]
        private Button _leaveButton;
        [Header("战斗界面显隐")]
        [SerializeField]
        [Tooltip("战斗视觉层根节点（含 BattlePanel 与 HUDEnemy），探索时隐藏，由战斗事件显隐")]
        private GameObject _combatRoot;
        [SerializeField]
        [Tooltip("进入场景时是否立即开战；关闭后由世界中的战斗入口交互触发")]
        private bool _autoStartOnStart = false;
        private BattleController _battlerController;
        private EnemyAI _enemyAI;
        //是否处于实际战斗过程中
        public bool IsBattleActive =>
            _battlerController != null &&
            _battlerController.CurrentState != BattleState.None &&
            !_battlerController.IsBattleOver;
        private BattleUnit _playerUnit;
        private BattleUnit _enemyUnit;
        private BattleUnit _selectedTarget;
        // 世界战斗入口可指定本次遭遇的敌人显示名；为空时沿用序列化的默认敌人名。
        private string _activeEnemyDisplayName;
        [Header("参战单位信息")]
        [SerializeField]
        private string _playerUnitId = "player";
        [SerializeField]
        private string _playerDisplayName = "玩家";
        [SerializeField]
        private string _enemyUnitId = "test_enemy";
        [SerializeField]
        private string _enemyDisplayName = "遭遇战敌人";
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            if (!ValidateReferences())
            {
                enabled = false;
                return;
            }
            // 探索状态先收起战斗界面，即使场景里忘了关也能回到干净状态
            SetCombatUIVisible(false);
            if (_autoStartOnStart)
            {
                InitializeBattle();
            }
        }
        private bool ValidateReferences()
        {
            if (_playerStatsController == null)
            {
                Debug.LogError("BattleInputPresenter: 没有配置玩家属性组件");
                return false;
            }
            if (_enemyStatsController == null)
            {
                Debug.LogError("BattleInputPresenter: 没有配置敌人属性组件");
                return false;
            }
            if (_statusText == null || _targetButton == null || _attackButton == null)
            {
                Debug.LogError("BattleInputPresenter: 战斗UI不完整");
                return false;
            }
            if (_combatRoot == null)
            {
                Debug.LogError("BattleInputPresenter: 没有绑定战斗界面根节点");
                return false;
            }
            if (string.IsNullOrWhiteSpace(_playerUnitId) ||
                string.IsNullOrWhiteSpace(_enemyUnitId) ||
                _playerUnitId == _enemyUnitId)
            {
                Debug.LogError("BattleInputPresenter: 参战单位 ID 无效或重复");
                return false;
            }
            return true;
        }

        public void InitializeBattle()
        {
            // 只在首次创建：重开先走 ExitBattle 回到 None 再复用同一实例，
            // 这样「退出」在重开路径上真实生效，而不是丢弃旧对象绕过状态。
            if (_battlerController == null)
            {
                _battlerController = new BattleController();
                _enemyAI = new EnemyAI(_battlerController);
            }
            _playerUnit = new BattleUnit(
                _playerUnitId,
                _playerDisplayName,
                _playerStatsController.Stats
                );
            string enemyDisplayName = string.IsNullOrWhiteSpace(_activeEnemyDisplayName)
                ? _enemyDisplayName
                : _activeEnemyDisplayName;
            _enemyUnit = new BattleUnit(
                 _enemyUnitId,
                 enemyDisplayName,
                _enemyStatsController.Stats
                 );
            List<BattleUnit> playerUnits = new List<BattleUnit> { _playerUnit };
            List<BattleUnit> enemyUnits = new List<BattleUnit> { _enemyUnit };
            bool started = _battlerController.StartBattle(playerUnits, enemyUnits);
            if (!started)
            {
                _statusText.text = "战斗启动失败";
                return;
            }
            _selectedTarget = _enemyUnit;
            RunEnemyTurnIfNeeded();
            RefreshBattleStatus();
        }

        /// <summary>
        /// 世界交互入口：从探索状态开始一场战斗。
        /// 战斗中、结算界面仍打开或组件未启用时返回 false，不改变任何状态。
        /// </summary>
        public bool TryStartBattleFromWorld()
        {
            // 无参入口沿用序列化配置的默认敌人名，避免上一次遭遇名残留。
            _activeEnemyDisplayName = null;
            return TryStartBattleFromWorldCore();
        }

        /// <summary>
        /// 世界交互入口：以指定敌人显示名开始战斗；战斗数值仍取自当前配置的敌人属性组件。
        /// 与无参重载共享同一套开战校验，不修改任何敌人配置数据。
        /// </summary>
        public bool TryStartBattleFromWorld(string enemyDisplayName)
        {
            _activeEnemyDisplayName = string.IsNullOrWhiteSpace(enemyDisplayName)
                ? null
                : enemyDisplayName.Trim();
            return TryStartBattleFromWorldCore();
        }

        private bool TryStartBattleFromWorldCore()
        {
            if (!enabled)
            {
                return false;
            }
            if (IsBattleActive)
            {
                return false;
            }
            if (_combatRoot != null && _combatRoot.activeSelf)
            {
                // 结算界面还开着：必须先「重新开始」或「离开战斗」，避免从背后直接再开一场
                return false;
            }
            if (_battlerController != null && _battlerController.CurrentState != BattleState.None)
            {
                if (!_battlerController.ExitBattle())
                {
                    return false;
                }
                RestoreCombatantsToFull();
            }
            InitializeBattle();
            return IsBattleActive;
        }

        private void RefreshBattleStatus()
        {
            if (_battlerController == null) return;
            string currentUnitName = _battlerController.CurrentUnit != null ?
                _battlerController.CurrentUnit.DisplayName
                : "无";
            string targetName = _selectedTarget != null ?
                _selectedTarget.DisplayName
                 : "无";
            // 终态时补一行中文结果：状态枚举名本身不足以让人一眼确认胜负
            string resultLine = string.Empty;
            if (_battlerController.IsBattleOver)
            {
                resultLine = _battlerController.CurrentState == BattleState.Victory
                    ? "\n战斗结果：胜利"
                    : "\n战斗结果：失败";
            }
            _statusText.text =
                $"战斗状态：{DescribeState(_battlerController.CurrentState)}\n" +
                $"当前行动者：{currentUnitName}\n" +
                $"当前目标：{targetName}" + resultLine;
            RefreshActionButtons();
        }

        /// <summary>
        /// 攻击按钮仅在玩家回合可点；重开与离开按钮只在终态出现。
        /// </summary>
        private void RefreshActionButtons()
        {
            if (_battlerController == null) return;
            bool isOver = _battlerController.IsBattleOver;
            if (_attackButton != null)
            {
                _attackButton.interactable =
                    _battlerController.CurrentState == BattleState.PlayerTurn &&
                    _selectedTarget != null &&
                    _selectedTarget.IsAlive &&
                    !isOver;
            }
            if (_restartButton != null)
            {
                _restartButton.gameObject.SetActive(isOver);
                _restartButton.interactable = isOver;
            }
            if (_leaveButton != null)
            {
                _leaveButton.gameObject.SetActive(isOver);
                _leaveButton.interactable = isOver;
            }
        }

        /// <summary>战斗阶段的中文名。枚举名直接上屏对玩家没有意义，映射属于表现层职责。</summary>
        private static string DescribeState(BattleState state)
        {
            switch (state)
            {
                case BattleState.None: return "未开始";
                case BattleState.Initializing: return "准备中";
                case BattleState.TurnStarting: return "回合开始";
                case BattleState.PlayerTurn: return "玩家回合";
                case BattleState.EnemyTurn: return "敌方回合";
                case BattleState.Resolving: return "结算中";
                case BattleState.Victory:
                case BattleState.Defeat:
                    return "战斗结束";
                default: return state.ToString();
            }
        }

        private void SetCombatUIVisible(bool visible)
        {
            if (_combatRoot != null && _combatRoot.activeSelf != visible)
            {
                _combatRoot.SetActive(visible);
            }
        }

        private void OnBattleStarted(BattleStartedEvent evt)
        {
            SetCombatUIVisible(true);
            RefreshActionButtons();
        }

        private void OnBattleEnded(BattleEndedEvent evt)
        {
            // 终态留在界面上展示胜负与重开/离开按钮，直到玩家主动离开
            SetCombatUIVisible(true);
            RefreshActionButtons();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<BattleStartedEvent>(OnBattleStarted);
            EventBus.Subscribe<BattleEndedEvent>(OnBattleEnded);
            if (_targetButton != null)
            {
                _targetButton.onClick.AddListener(OnTargetButtonClicked);
            }
            if (_attackButton != null)
            {
                _attackButton.onClick.AddListener(OnAttackButtonClicked);
            }
            if (_restartButton != null)
            {
                _restartButton.onClick.AddListener(OnRestartButtonClicked);
            }
            if (_leaveButton != null)
            {
                _leaveButton.onClick.AddListener(OnLeaveButtonClicked);
            }
        }
        private void OnDisable()
        {
            EventBus.Unsubscribe<BattleStartedEvent>(OnBattleStarted);
            EventBus.Unsubscribe<BattleEndedEvent>(OnBattleEnded);
            if (_targetButton != null)
            {
                _targetButton.onClick.RemoveListener(OnTargetButtonClicked);
            }
            if (_attackButton != null)
            {
                _attackButton.onClick.RemoveListener(OnAttackButtonClicked);
            }
            if (_restartButton != null)
            {
                _restartButton.onClick.RemoveListener(OnRestartButtonClicked);
            }
            if (_leaveButton != null)
            {
                _leaveButton.onClick.RemoveListener(OnLeaveButtonClicked);
            }
        }
        private void OnTargetButtonClicked()
        {
            if (_battlerController == null || _battlerController.IsBattleOver) return;
            if (_enemyUnit == null || !_enemyUnit.IsAlive)
            {
                _statusText.text = "目标已死亡或不存在";
                return;
            }
            _selectedTarget = _enemyUnit;
            RefreshBattleStatus();
        }
        private void RunEnemyTurnIfNeeded()
        {
            if (_battlerController == null || _enemyAI == null) return;
            if (_battlerController.CurrentState != BattleState.EnemyTurn) return;
            _enemyAI.ExecuteTurn();
         }
        private void OnAttackButtonClicked()
        {
            if (_battlerController == null || _battlerController.IsBattleOver) return;
            if (_battlerController.CurrentState != BattleState.PlayerTurn)
            {
                _statusText.text = "当前不是玩家回合 无法攻击";
                return;
            }
            if (_selectedTarget == null)
            {
                _statusText.text = "请先选择攻击目标";
                return;
            }
            bool success = _battlerController.RequestAttack(_selectedTarget);
            if (!success)
            {
                _statusText.text = "攻击请求失败";
                return;
            }
            RunEnemyTurnIfNeeded();
            RefreshBattleStatus();
        }
        /// <summary>
        /// 重开战斗：只在终态可用。先经退出协议回到 None，再把双方恢复满状态，
        /// 否则阵亡方会让 StartBattle 的「双方至少一人存活」校验失败。
        /// </summary>
        private void OnRestartButtonClicked()
        {
            if (_battlerController == null) return;
            if (!_battlerController.IsBattleOver) return;
            if (!_battlerController.ExitBattle())
            {
                _statusText.text = "退出战斗失败";
                return;
            }
            RestoreCombatantsToFull();
            InitializeBattle();
        }

        /// <summary>
        /// 离开战斗：只在终态可用。退出战斗状态并收起战斗界面回到探索。
        /// 敌方恢复满状态以便再次挑战；玩家保留剩余 HP，若已阵亡则一并恢复
        /// （当前没有死亡流程，避免以 0 HP 继续探索）。
        /// </summary>
        private void OnLeaveButtonClicked()
        {
            if (_battlerController == null || !_battlerController.IsBattleOver) return;
            if (!_battlerController.ExitBattle())
            {
                _statusText.text = "退出战斗失败";
                return;
            }
            if (_enemyStatsController != null && _enemyStatsController.Stats != null)
            {
                _enemyStatsController.Stats.ResetToFull();
            }
            if (_playerStatsController != null &&
                _playerStatsController.Stats != null &&
                _playerStatsController.Stats.IsDead)
            {
                _playerStatsController.Stats.ResetToFull();
            }
            SetCombatUIVisible(false);
        }

        private void RestoreCombatantsToFull()
        {
            if (_playerStatsController != null && _playerStatsController.Stats != null)
            {
                _playerStatsController.Stats.ResetToFull();
            }
            if (_enemyStatsController != null && _enemyStatsController.Stats != null)
            {
                _enemyStatsController.Stats.ResetToFull();
            }
        }
    }
}
