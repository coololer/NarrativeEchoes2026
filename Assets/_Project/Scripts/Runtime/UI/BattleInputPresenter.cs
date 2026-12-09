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
    /// 负责接收UI操作并向BattleController发出请求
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
        private BattleController _battlerController;
        private EnemyAI _enemyAI;
        private BattleUnit _playerUnit;
        private BattleUnit _enemyUnit;
        private BattleUnit _selectedTarget;
        [Header("参战单位信息")]
        [SerializeField]
        private string _playerUnitId = "player";
        [SerializeField]
        private string _playerDisplayName = "玩家";
        [SerializeField]
        private string _enemyUnitId = "test_enemy";
        [SerializeField]
        private string _enemyDisplayName = "测试敌人";
        // Start is called once before the first execution of Update after the MonoBehaviour is created
        void Start()
        {
            if (!ValidateReferences())
            {
                enabled = false;
                return;
            }
            InitializeBattle();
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
            _battlerController = new BattleController();
            _enemyAI = new EnemyAI(_battlerController);
            _playerUnit = new BattleUnit(
                _playerUnitId,
                _playerDisplayName,
                _playerStatsController.Stats
                );
            _enemyUnit = new BattleUnit(
                 _enemyUnitId,
                 _enemyDisplayName,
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
        private void RefreshBattleStatus()
        {
            if (_battlerController == null) return;
            string currentUnitName = _battlerController.CurrentUnit != null ?
                _battlerController.CurrentUnit.DisplayName
                : "无";
            string targetName = _selectedTarget != null ?
                _selectedTarget.DisplayName
                 : "无";
            _statusText.text =
                $"战斗状态：{_battlerController.CurrentState}\n" +
                $"当前行动者：{currentUnitName}\n" +
                $"当前目标：{targetName}";
            _attackButton.interactable =
                _battlerController.CurrentState == BattleState.PlayerTurn
                && _selectedTarget != null &&
                _selectedTarget.IsAlive &&
                !_battlerController.IsBattleOver;
        }
        private void OnEnable()
        {
            if (_targetButton != null)
            {
                _targetButton.onClick.AddListener(OnTargetButtonClicked);
            }
            if (_attackButton != null)
            {
                _attackButton.onClick.AddListener(OnAttackButtonClicked);
            }
        }
        private void OnDisable()
        {
            if (_targetButton != null)
            {
                _targetButton.onClick.RemoveListener(OnTargetButtonClicked);
            }
            if (_attackButton != null)
            {
                _attackButton.onClick.RemoveListener(OnAttackButtonClicked);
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
    }
}
