namespace NarrativeEchoes.Combat
{
    /// <summary>
    /// 战斗阶段。阶段之间互斥且有序，所以用枚举而不是若干 bool：
    /// bool 组合会允许「玩家回合」与「敌人回合」同时为真这类非法态，
    /// 枚举则让 switch 必须穷举，新增阶段时编译器会指出未处理的分支。
    /// </summary>
    public enum BattleState
    {
        /// <summary>不在战斗中，场景常态。</summary>
        None,

        /// <summary>初始化战斗：收集参战单位、建立先攻顺序。</summary>
        Initializing,

        /// <summary>开始一个行动回合：确定当前行动者。</summary>
        TurnStarting,

        /// <summary>等待玩家输入行动。</summary>
        PlayerTurn,

        /// <summary>敌人决策并执行行动。</summary>
        EnemyTurn,

        /// <summary>结算本次行动结果（伤害、死亡、胜负）。</summary>
        Resolving,

        /// <summary>玩家胜利，等待退出战斗。</summary>
        Victory,

        /// <summary>玩家失败，等待退出战斗。</summary>
        Defeat
    }
}
