using UnityEngine;
using NarrativeEchoes.Character;
using NarrativeEchoes.Core;
using UnityEngine.InputSystem;
using NUnit.Framework;
using System.Collections.Generic;

namespace NarrativeEchoes.Combat
{
    /// <summary>
    /// Day18 临时手动验收工具 通过键盘驱动 battleController
    /// </summary>
    
    public class BattleManualTestDriver : MonoBehaviour
    {
        [Header("参战角色")]
        [SerializeField]
        private CharacterStatsController _playerStatsController;
        [SerializeField]
        private CharacterStatsController _enemyStatsController;

        private BattleController _battlerController;
        private BattleUnit _playerUnit;
        private BattleUnit _enemyUnit;
        private string _lastMessage = "等待开始测试";

        private void Awake()
        {
            _battlerController = new BattleController();
        }
        private void OnEnable()
        {
            EventBus.Subscribe<BattleStartedEvent>(OnBattlerStarted);
            EventBus.Subscribe<BattleEndedEvent>(OnBattlerEnded);
        }
        private void OnDisable()
        {
            EventBus.Unsubscribe<BattleStartedEvent>(OnBattlerStarted);
            EventBus.Unsubscribe<BattleEndedEvent>(OnBattlerEnded);
        }
        private void StartTestBattle()
        {
            if (_playerStatsController == null || _enemyStatsController == null)
            {
                _lastMessage = "先配置玩家和敌人的属性组件";
                Debug.LogError("[BattleManualTest]" + _lastMessage);
                return;
            }
            CharacterStats playerStats = _playerStatsController.Stats;
            CharacterStats enemyStats = _enemyStatsController.Stats;
            if (playerStats == null || enemyStats == null)
            {
                _lastMessage = "角色属性初始化失败";
                Debug.LogError("[BattleManualTest]" + _lastMessage);
                return;
            }
            if (string.IsNullOrWhiteSpace(playerStats.OwnerId) || string.IsNullOrWhiteSpace(enemyStats.OwnerId))
            {
                _lastMessage = "检查角色的ID 非空且不同";
                Debug.LogError("[BattleManualTest]" + _lastMessage);
                return;
            }
            _playerUnit = new BattleUnit(
                playerStats.OwnerId,
                "玩家",
                playerStats
                );
            _enemyUnit = new BattleUnit(
                enemyStats.OwnerId,
                "测试敌人",
                enemyStats
                );
            List<BattleUnit> players = new List<BattleUnit> { _playerUnit };
            List<BattleUnit> enemys = new List<BattleUnit> { _enemyUnit };
            bool success = _battlerController.StartBattle(players, enemys);
            _lastMessage = success ?
                "战斗开始成功" : "战斗开始失败，请检查当前状态或队伍";
            Debug.Log("[BattlerTest] " + _lastMessage);
            PrintBattlerState();
        }
        private void AttackEnemy()
        {
            if (_battlerController == null) return;
            int previousHP = _enemyUnit == null ? 0 : _enemyUnit.Stats.CurrentHP;
            bool success = _battlerController.RequestAttack(_enemyUnit);
            int currentHP= _enemyUnit == null ? 0 : _enemyUnit.Stats.CurrentHP;
            _lastMessage = success ?
                $"攻击成功 敌人HP: {previousHP} ->{currentHP}"
                : "攻击被拒绝 未执行";
            Debug.Log("[BattleMTest] " + _lastMessage);
            PrintBattlerState();
        }

        public void EndEnemyTurn()
        {
            if (_battlerController == null || _battlerController.CurrentState != BattleState.EnemyTurn)
            {
                _lastMessage = "当前不是敌人回合 不能模拟结束敌人行动";
                Debug.LogError("[BattlerMTest] " + _lastMessage);
                return;
            }
            bool success = _battlerController.EndCurrentTurn();
            _lastMessage = success ?
                "已模拟敌人行动结束" : "结束敌人回合失败";
            Debug.Log("[BattlerMTest] " + _lastMessage);
            PrintBattlerState();
        }


        // Update is called once per frame
        void Update()
        {
            if (Keyboard.current == null) return;
            if (Keyboard.current.bKey.wasPressedThisFrame)
            { StartTestBattle(); }
            if (Keyboard.current.aKey.wasPressedThisFrame)
            {
                AttackEnemy();
            }
            if (Keyboard.current.nKey.wasPressedThisFrame)
            {
                EndEnemyTurn();
            }
            if (Keyboard.current.iKey.wasPressedThisFrame)
            {
                TestInvalidTarget();
            }

        }
        public void TestInvalidTarget()
        {
            if (_battlerController == null || _playerUnit == null) return;
            int previousHP = _playerUnit.Stats.CurrentHP;
            bool success = _battlerController.RequestAttack(_playerUnit);
            int currentHP = _playerUnit.Stats.CurrentHP;
            _lastMessage = !success && previousHP == currentHP
                ? "无效目标测试通过：请求被拒 玩家HP未变化"
                : "无效目标测试异常 请检查状态";
            Debug.Log("[BattlerTest] " + _lastMessage);

        }

        private void OnBattlerStarted(BattleStartedEvent evt)
        {
            Debug.Log("[BattlerTest]  战斗开始事件 玩家 " + evt.PlayerCount);
        }
        private void OnBattlerEnded(BattleEndedEvent evt)
        {
            Debug.Log(evt.IsVictory ?"[BattlerTest] 收到胜利事件": "[BattlerTest] 收到失败事件");
        }
        private void PrintBattlerState()
        {
            if (_battlerController == null)
            {
                return;
            }
            BattleUnit current = _battlerController.CurrentUnit;
            string currentName = current == null ? "无" : current.DisplayName;
            Debug.Log(
                $"[BattleTest] state={_battlerController.CurrentState}, " +
                $"CurrentUnit={currentName}," +
                $"PlayerHP={GetHP(_playerUnit)}" +
                $"EnemyHP={GetHP(_enemyUnit)}"
                );
        }
        private int GetHP(BattleUnit unit)
        {
            return unit == null ? 0 : unit.Stats.CurrentHP;
        }
        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(20, 20, 430, 180), GUI.skin.box);

            GUILayout.Label("Day 18 Battle Manual Test");
            GUILayout.Label("B : 开始战斗");
            GUILayout.Label("I: 无效目标测试（玩家攻击自己）");
            GUILayout.Label("A: 玩家普通攻击");
            GUILayout.Label("N: 模拟结束敌人回合");

            GUILayout.Space(8);
            GUILayout.Label("状态: " +
                (_battlerController == null ? "未初始化" : _battlerController.CurrentState.ToString()));
            GUILayout.Label("当前行动者: " +
                (_battlerController == null||_battlerController .CurrentUnit==null ? 
                "无"
                : _battlerController.CurrentUnit.DisplayName));
            GUILayout.Label("玩家HP: " + GetHP(_playerUnit));
            GUILayout.Label("敌人HP: " + GetHP(_enemyUnit));
            GUILayout.Label("最近操作："+_lastMessage);
            
            GUILayout.EndArea();

        }
    }
}