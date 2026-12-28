using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NarrativeEchoes.Inventory;
using NarrativeEchoes.Narrative;
using NarrativeEchoes.Quest;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// 将 GameContext 的只读快照格式化为提示词中的【当前游戏状态】段落。
    /// 只输出面向对话的自然中文描述：
    /// 不倾倒隐藏剧情变量、不暴露物品 / 任务内部 ID、不输出英文枚举名。
    /// 本类只读取上下文，不修改任何游戏状态。
    /// </summary>
    public sealed class GameContextFormatter
    {
        /// <summary>约定：以该前缀开头的剧情变量视为对外可见。</summary>
        public const string PublicStoryVariablePrefix = "public_";

        private readonly HashSet<string> _visibleStoryVariableWhitelist;

        /// <summary>
        /// 使用默认可见性策略：仅 public_ 前缀的剧情变量会写入提示词。
        /// </summary>
        public GameContextFormatter()
            : this(null)
        {
        }

        /// <summary>
        /// 使用额外白名单构建格式化器。
        /// 白名单内的变量键与 public_ 前缀变量一起对 LLM 可见，其余变量一律隐藏。
        /// </summary>
        public GameContextFormatter(
            IEnumerable<string> visibleStoryVariableWhitelist)
        {
            _visibleStoryVariableWhitelist =
                new HashSet<string>(StringComparer.Ordinal);

            if (visibleStoryVariableWhitelist == null)
                return;

            foreach (string key in visibleStoryVariableWhitelist)
            {
                if (!string.IsNullOrWhiteSpace(key))
                {
                    _visibleStoryVariableWhitelist.Add(key.Trim());
                }
            }
        }

        /// <summary>
        /// 把上下文追加到构建器。context 为空时输出明确的缺失提示。
        /// </summary>
        public void Append(StringBuilder builder, GameContext context)
        {
            if (builder == null)
                throw new ArgumentNullException(nameof(builder));

            if (context == null)
            {
                builder.AppendLine("当前没有可用的游戏上下文。");
                return;
            }

            AppendCharacterStats(builder, context);
            AppendInventory(builder, context);
            AppendQuests(builder, context);
            AppendStoryVariables(builder, context);
        }

        private void AppendCharacterStats(
            StringBuilder builder,
            GameContext context)
        {
            builder.AppendLine("玩家属性：");

            if (context.Stats == null)
            {
                builder.AppendLine("当前不可用。");
                return;
            }

            var stats = context.Stats;

            builder.AppendLine(
                $"HP：{stats.CurrentHP}/{stats.MaxHP}");

            builder.AppendLine(
                $"MP：{stats.CurrentMP}/{stats.MaxMP}");

            builder.AppendLine($"攻击：{stats.Attack}");
            builder.AppendLine($"防御：{stats.Defense}");
            builder.AppendLine($"速度：{stats.Speed}");
            builder.AppendLine($"意志：{stats.Willpower}");
            builder.AppendLine($"幸运：{stats.Luck}");
        }

        private void AppendInventory(
            StringBuilder builder,
            GameContext context)
        {
            builder.AppendLine("玩家背包：");

            if (context.Inventory == null)
            {
                builder.AppendLine("当前不可用。");
                return;
            }

            var counts = context.Inventory.Counts;

            if (counts == null || counts.Count == 0)
            {
                builder.AppendLine("没有持有物品。");
                return;
            }

            foreach (var pair in counts.OrderBy(
                item => item.Key,
                StringComparer.Ordinal))
            {
                if (pair.Value <= 0)
                    continue;

                ItemData item =
                    context.Inventory.GetItemData(pair.Key);

                string displayName = item != null &&
                    !string.IsNullOrWhiteSpace(item.DisplayName)
                    ? item.DisplayName
                    : "未识别物品";

                // 只输出展示名与数量，不把物品内部 ID 交给模型。
                builder.AppendLine(
                    $"- {displayName} × {pair.Value}");
            }
        }

        private void AppendQuests(
            StringBuilder builder,
            GameContext context)
        {
            builder.AppendLine("玩家任务：");

            if (context.Quests == null ||
                context.Quests.Quests == null ||
                context.Quests.Quests.Count == 0)
            {
                builder.AppendLine("当前没有任务记录。");
                return;
            }

            foreach (QuestRuntime quest in context.Quests.Quests
                .OrderBy(
                    item => item.Data.QuestId,
                    StringComparer.Ordinal))
            {
                if (quest == null || quest.Data == null)
                    continue;

                // 不输出 QuestId，状态映射为中文，避免模型把内部标识抄进回复。
                builder.AppendLine(
                    $"- {quest.Data.Title}（状态：{ToChineseState(quest.State)}）");

                if (!string.IsNullOrWhiteSpace(quest.Data.Description))
                {
                    builder.AppendLine(
                        $"  描述：{quest.Data.Description}");
                }

                AppendQuestObjectives(builder, quest);
            }
        }

        private static void AppendQuestObjectives(
            StringBuilder builder,
            QuestRuntime quest)
        {
            IReadOnlyList<QuestObjectiveRuntime> objectives =
                quest.Objectives;

            if (objectives == null || objectives.Count == 0)
                return;

            builder.AppendLine("  目标进度：");

            for (int i = 0; i < objectives.Count; i++)
            {
                QuestObjectiveRuntime objective = objectives[i];

                if (objective == null || objective.Data == null)
                    continue;

                string description = string.IsNullOrWhiteSpace(
                    objective.Data.Description)
                    ? "未命名目标"
                    : objective.Data.Description;

                builder.AppendLine(
                    $"  - {description}：{objective.CurrentAmount}/{objective.RequiredAmount}");
            }
        }

        private void AppendStoryVariables(
            StringBuilder builder,
            GameContext context)
        {
            builder.AppendLine("可公开的剧情变量：");

            if (context.StoryVariables == null ||
                context.StoryVariables.Count == 0)
            {
                builder.AppendLine("当前没有已记录的剧情变量。");
                return;
            }

            bool hasVisibleVariable = false;

            foreach (var pair in context.StoryVariables.OrderBy(
                item => item.Key,
                StringComparer.Ordinal))
            {
                if (!IsStoryVariableVisible(pair.Key))
                    continue;

                hasVisibleVariable = true;

                builder.AppendLine(
                    $"- {FormatStoryVariableName(pair.Key)} = {pair.Value}");
            }

            if (!hasVisibleVariable)
            {
                builder.AppendLine("当前没有可公开的剧情变量。");
            }
        }

        private bool IsStoryVariableVisible(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
                return false;

            if (key.StartsWith(
                PublicStoryVariablePrefix,
                StringComparison.Ordinal))
            {
                return true;
            }

            return _visibleStoryVariableWhitelist.Contains(key);
        }

        private static string FormatStoryVariableName(string key)
        {
            if (!key.StartsWith(
                PublicStoryVariablePrefix,
                StringComparison.Ordinal))
            {
                return key;
            }

            string name = key.Substring(PublicStoryVariablePrefix.Length);
            return name.Length > 0 ? name : key;
        }

        private static string ToChineseState(QuestState state)
        {
            switch (state)
            {
                case QuestState.Locked:
                    return "未解锁";
                case QuestState.Available:
                    return "可接取";
                case QuestState.InProgress:
                    return "进行中";
                case QuestState.ReadyToTurnIn:
                    return "待提交";
                case QuestState.Completed:
                    return "已完成";
                case QuestState.Failed:
                    return "已失败";
                default:
                    return "未知状态";
            }
        }
    }
}
