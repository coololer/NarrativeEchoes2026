// 全部跨系统事件的定义集中处。新增事件一律加在这里。
// 事件只携带数据，不携带 GameObject 引用，便于存档与测试。
namespace NarrativeEchoes.Core
{
    /// <summary>
    /// 玩家在世界中拾取到物品。携带稳定 ID、显示名与本次实际入包数量；
    /// 由 ItemPickup 在入包成功后发布，拾取受阻（堆叠已满）时不发布。
    /// </summary>
    public readonly struct ItemPickedUpEvent
    {
        /// <summary>被拾取物品的稳定 ID。</summary>
        public readonly string ItemId;

        /// <summary>显示名，供 UI 直接使用，避免 UI 反查物品配置。</summary>
        public readonly string DisplayName;

        /// <summary>本次实际入包数量，可能小于物体上配置的总量。</summary>
        public readonly int Amount;

        public ItemPickedUpEvent(string itemId, string displayName, int amount)
        {
            ItemId = itemId;
            DisplayName = displayName;
            Amount = amount;
        }
    }

    /// <summary>
    /// 背包物品数量增加。AddedAmount 为本次实际入包数量，
    /// 受堆叠上限限制时可能小于请求数量；TotalAmount 为增加后的持有总数。
    /// </summary>
    public readonly struct ItemAddedEvent
    {
        public readonly string ItemId;
        public readonly int AddedAmount;
        public readonly int TotalAmount;
        public ItemAddedEvent(string itemId, int addAmount, int totalAmount)
        {
            ItemId = itemId;
            AddedAmount = addAmount;
            TotalAmount = totalAmount;
        }
    }

    /// <summary>
    /// 背包物品数量减少。RemovedAmount 为本次实际移除数量，
    /// 请求量超过持有量时等于持有量；TotalAmount 为移除后的剩余总数。
    /// </summary>
    public readonly struct ItemRemovedEvent
    {
        public readonly string ItemId;
        public readonly int RemovedAmount;
        public readonly int RemaingAmount;
        public ItemRemovedEvent(string itemId, int removedAmount, int remaingAmount)
        {
            ItemId = itemId;
            RemovedAmount = removedAmount;
            RemaingAmount = remaingAmount;
        }
    }

    /// <summary>背包内容发生变化，UI 收到后重新读取数据并刷新。</summary>
    public readonly struct InventoryChangedEvent
    {
    }

    /// <summary>玩家使用了一件消耗品。</summary>
    public readonly struct ItemUsedEvent
    {
        public readonly string ItemId;

        public ItemUsedEvent(string itemId)
        {
            ItemId = itemId;
        }
    }


    public readonly struct InteractTargetChangedEvent
    {
        /// <summary>当前目标的提示短语，空表示没有可交互目标。</summary>
        public readonly string Prompt;

        public InteractTargetChangedEvent(string prompt)
        {
            Prompt = prompt;
        }
    }

    /// <summary>
    /// 请求显示一段对话。由 NPC 等交互对象发布，UI 只负责呈现。
    /// </summary>
    public readonly struct DialogueRequestedEvent
    {
        /// <summary>说话人显示名。</summary>
        public readonly string Speaker;

        /// <summary>
        /// 这次对话所属 NPC 的稳定 ID。UI 自己不认识 NPC，
        /// 只能靠它把身份带到结束事件，任务系统据此匹配 TalkToNPC 目标。
        /// </summary>
        public readonly string NpcId;

        /// <summary>对话内容，按行存放，UI 逐行推进。</summary>
        public readonly string[] Lines;

        public DialogueRequestedEvent(string speaker, string npcId, string[] lines)
        {
            Speaker = speaker;
            NpcId = npcId;
            Lines = lines;
        }
    }
    /// <summary>
    ///请求启动一段数据驱动叙事
    /// </summary>
    public readonly struct NarrativeRequestedEvent
    {
        public readonly string NarrativeId;
        public readonly string NpcId;
        public NarrativeRequestedEvent(string narrativeId, string npcId)
        {
            NarrativeId = narrativeId;
            NpcId = npcId??string.Empty;
        }
    }
    /// <summary>
    ///叙事执行器进入DialogueNode后 通知UI展示当前节点
    /// </summary>
    public readonly struct NarrativeDialoguePresentedEvent
    {
        public readonly string Speaker;
        public readonly string Text;
        public readonly string NpcId;
        public NarrativeDialoguePresentedEvent(
            string speaker, string text, string npcid
            )
        {
            Speaker = speaker ?? string.Empty;
            Text = text ?? string.Empty;
            NpcId = npcid ?? string.Empty;
        }
    }
    /// <summary>
    ///通知UI展示当前Choice节点的选项
    /// </summary>
    public readonly struct NarrativeChoicePresentedEvent
    {
        public readonly string[] OptionIds;
        public readonly string[] DisplayTexts;
        public NarrativeChoicePresentedEvent(
            string[] optionIds, string[] displaytexts
            )
        {
            OptionIds = optionIds ?? System.Array.Empty<string>();
            DisplayTexts = displaytexts ?? System.Array.Empty<string>();
        }
    }
    /// <summary>
    /// 通知叙事系统 玩家选择了哪个选项
    /// UI将玩家选择的optionId 返回给叙事系统
    /// </summary>
    public readonly struct NarrativeChoiceSelectedEvent
    {
        public readonly string OptionId;
        public NarrativeChoiceSelectedEvent(string optionId)
        {
            OptionId = optionId ?? string.Empty;
        }
    }
    /// <summary>
    /// 玩家请求推进当前叙事对话
    /// </summary>
    public readonly struct NarrativeContinueRequestedEvent
    {
    }
    /// <summary>
    /// 叙事对话界面关闭：正常结束、玩家取消或执行失败都会发布，UI 收到后收起面板。
    /// 不代表对话正常走完；是否需要推进任务请看 DialogueClosedEvent。
    /// </summary>
    public readonly struct NarrativeDialogueEndedEvent
    {
    }

    /// <summary>
    /// 对话开始显示。玩家控制、交互检测等系统订阅后应暂停接受输入。
    /// </summary>
    public readonly struct DialogueOpenedEvent
    {
    }
    /// <summary>
    /// 对话被取消（玩家按 ESC）或异常中断（执行失败 / Presenter 被禁用）。
    /// 订阅方恢复输入与交互检测；与 DialogueClosedEvent 互斥，收到本事件时不推进 TalkToNPC 任务。
    /// </summary>
    public readonly struct DialogueAbortedEvent
    {

    }
    /// <summary>
    /// 对话结束。订阅方恢复输入。
    /// 只在玩家真正读完一段对话时发布，因此 NpcId 可作为「这段对话完成了」的依据；
    /// 不带 NPC 身份的对话（将来的旁白等）其 NpcId 为空串，不代表任何 NPC。
    /// </summary>
    public readonly struct DialogueClosedEvent
    {
        /// <summary>刚结束的这段对话所属 NPC 的稳定 ID，无身份时为空串。</summary>
        public readonly string NpcId;

        public DialogueClosedEvent(string npcId)
        {
            NpcId = npcId ?? string.Empty;
        }
    }

    /// <summary>
    /// 角色生命值变化。OwnerId 是属性所属角色的稳定 ID：
    /// 场上只有一个角色时用不到，多角色（P3 战斗）时必须靠它过滤，
    /// 否则敌人掉血会刷新玩家 HUD。
    /// </summary>
    public readonly struct HealthChangedEvent
    {
        /// <summary>属性所属角色的稳定 ID，来自 CharacterStatsData.CharacterId。</summary>
        public readonly string OwnerId;
        public readonly int CurrentHP;
        public readonly int MaxHP;

        public HealthChangedEvent(string ownerId, int currentHP, int maxHP)
        {
            OwnerId = ownerId;
            CurrentHP = currentHP;
            MaxHP = maxHP;
        }
    }

    /// <summary>
    /// 角色魔法值变化。OwnerId 语义与 HealthChangedEvent 一致。
    /// </summary>
    public readonly struct ManaChangedEvent
    {
        /// <summary>属性所属角色的稳定 ID，来自 CharacterStatsData.CharacterId。</summary>
        public readonly string OwnerId;
        public readonly int CurrentMP;
        public readonly int MaxMP;

        public ManaChangedEvent(string ownerId, int currentMP, int maxMP)
        {
            OwnerId = ownerId;
            CurrentMP = currentMP;
            MaxMP = maxMP;
        }
    }
    /// <summary>
    /// 一场战斗成功开始
    /// </summary>
    public readonly struct BattleStartedEvent
    {
        public readonly int PlayerCount;
        public readonly int EnemyCount;
        public BattleStartedEvent(int playerCount, int enemyCount)
        {
            PlayerCount = playerCount;
            EnemyCount = enemyCount;
        }
    }
    /// <summary>
    ///一次战斗胜利或者失败终态
    /// </summary>
    public readonly struct BattleEndedEvent
    {
        public readonly bool IsVictory;
        public BattleEndedEvent(bool isVictory)
        {
            IsVictory = isVictory;
        }
    }

    /// <summary>
    /// 一场战斗已正式退出：结算后离开或重开前先退出，战斗状态回到 None。
    /// 与 BattleEndedEvent 区分：Ended 只表示分出胜负、战斗界面仍可停留展示结算，
    /// Exited 才代表真正回到探索，交互检测等系统据此恢复。
    /// </summary>
    public readonly struct BattleExitedEvent
    {
    }

    /// <summary>
    /// 功能窗口（背包 / 任务 / 存档）整体显隐状态变化。
    /// 任意功能窗口打开时 IsAnyOpen 为 true；玩家移动与交互检测据此暂停输入，
    /// 全部关闭后恢复。对话与战斗各有独立事件，不由本事件表达。
    /// </summary>
    public readonly struct UIWindowStateChangedEvent
    {
        public readonly bool IsAnyOpen;

        public UIWindowStateChangedEvent(bool isAnyOpen)
        {
            IsAnyOpen = isAnyOpen;
        }
    }

    /// <summary>
    /// 一名敌方单位被击败。由 BattleController 在伤害结算后判定并发布，
    /// 一次攻击造成的「存活 → 死亡」转移只对应一次事件；玩家阵亡不发布此事件，
    /// 整场失败由 <see cref="BattleEndedEvent"/> 表达。
    /// </summary>
    public readonly struct EnemyKilledEvent
    {
        /// <summary>
        /// 被击败敌人的稳定 ID，取自 BattleUnit.UnitId（战斗域身份，源自 BattleInputPresenter 配置），
        /// 任务目标的 TargetId 按它匹配。注意不是 CharacterStats.OwnerId——两者可能不同。
        /// </summary>
        public readonly string EnemyId;

        /// <summary>显示名，供日志与 UI 直接使用，避免反查配置。</summary>
        public readonly string DisplayName;

        public EnemyKilledEvent(string enemyId, string displayName)
        {
            EnemyId = enemyId ?? string.Empty;
            DisplayName = displayName ?? string.Empty;
        }
    }

    /// <summary>
    /// 任务数据发生变化，UI 收到后重新读取 QuestManager 并刷新。
    /// 只带 QuestId、不带状态与进度：进度推进时状态可能不变（InProgress → InProgress），
    /// 若只在状态变化时发布，UI 就看不到 2/3 → 3/3 这一步。订阅方一律重读，不缓存事件里的数据。
    /// </summary>
    public readonly struct QuestChangedEvent
    {
        /// <summary>发生变化的任务稳定 ID。</summary>
        public readonly string QuestId;

        public QuestChangedEvent(string questId)
        {
            QuestId = questId ?? string.Empty;
        }
    }

    /// <summary>
    /// 玩家抵达某个结局。仅携带结局稳定 ID，由结局演出与环境表现层消费；
    /// 发布方只负责在结局真正成立时广播一次，不关心灯光与声音如何呈现。
    /// </summary>
    public readonly struct EndingReachedEvent
    {
        /// <summary>结局稳定 ID，对应 DuskCourtEndingStager 中登记的结局。</summary>
        public readonly string EndingId;

        public EndingReachedEvent(string endingId)
        {
            EndingId = endingId ?? string.Empty;
        }
    }

    /// <summary>
    /// 结局演出播放完成。由 DuskCourtEndingStager 在过渡自然结束时发布一次，
    /// 供结局摘要面板等待演出结束后再显示；场景卸载或组件被禁用不会发布此事件。
    /// </summary>
    public readonly struct EndingStageCompletedEvent
    {
        /// <summary>刚刚完成演出的结局稳定 ID，与 EndingReachedEvent 中的 ID 对应。</summary>
        public readonly string EndingId;

        public EndingStageCompletedEvent(string endingId)
        {
            EndingId = endingId ?? string.Empty;
        }
    }
}
