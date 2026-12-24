using System;

namespace NarrativeEchoes.Quest
{
    /// <summary>
    /// 一条奖励的发放进度。要求多少只读自 QuestItemRewardData，已发多少只写在这里——
    /// 与任务目标是同一套思路：配置不可变、运行期进度另存。
    /// 背包放不下时只发一部分，靠 GrantedAmount 记住还欠玩家多少，
    /// 下次提交只补发剩余，不会重复发放。
    /// </summary>
    public class QuestRewardRuntime
    {
        /// <summary>该进度对应的奖励配置，构造后不再替换。</summary>
        public QuestItemRewardData Data { get; }

        /// <summary>已成功入包的数量，恒在 0 与 RequiredAmount 之间。</summary>
        public int GrantedAmount { get; private set; }

        /// <summary>
        /// 配置要求发放的数量。配置为 0 或负数时按 1 处理：
        /// 与背包「未登记 ID 一律 0」的策略相反，奖励配置错误时宁可多发 1 个，
        /// 也不要出现「任务有奖励条目却一个都不发」。
        /// </summary>
        public int RequiredAmount => Data.Amount < 1 ? 1 : Data.Amount;

        /// <summary>还欠玩家多少，未发放完时为正值。</summary>
        public int RemainingAmount => RequiredAmount - GrantedAmount;

        /// <summary>该条奖励是否已全部到账。</summary>
        public bool IsGranted => RemainingAmount <= 0;

        /// <param name="data">奖励配置。为空说明调用方没有校验，直接失败而非容忍。</param>
        public QuestRewardRuntime(QuestItemRewardData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            Data = data;
            GrantedAmount = 0;
        }

        /// <summary>
        /// 登记本次实际发放的数量，返回真正记账的数量。
        /// 非正数量、已发满都返回 0；记账上限是配置要求量，
        /// 因此背包返回超量时不会把「已发」推到要求之上。
        /// </summary>
        public int AddGranted(int amount)
        {
            if (amount <= 0 || IsGranted) return 0;

            int room = RemainingAmount;
            int applied = amount < room ? amount : room;
            GrantedAmount += applied;
            return applied;
        }
        //恢复存档中的奖励发放记录
        public bool RestoreGrantedAmount(int amount)
        {
            if (amount < 0 || amount > RequiredAmount) return false;
            GrantedAmount = amount;
            return true;
        }
    }
}
