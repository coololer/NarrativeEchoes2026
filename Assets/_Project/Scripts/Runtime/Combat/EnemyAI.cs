using System.Collections.Generic;
using UnityEngine;
namespace NarrativeEchoes.Combat
{
    public class EnemyAI
    {
        private readonly BattleController _battleController;
        /// <summary> 通过战斗协调器执行敌人行动</summary>
        public EnemyAI(BattleController battleController)
        {
            _battleController = battleController;
        }
        //尝试执行一次敌人行动
        public bool ExecuteTurn()
        {
            if (_battleController == null) return false;
            if (_battleController.CurrentState != BattleState.EnemyTurn) return false;
            IReadOnlyList<BattleUnit> players = _battleController.PlayerUnits;
            for (int i = 0; i < players.Count; i++)
            {
                BattleUnit target = players[i];
                if (target == null || !target.IsAlive)
                {
                    continue;
                }
                return _battleController.RequestEnemyAttack(target);
            }
            return false;
        }
    }
}
