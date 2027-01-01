using System;
using System.Collections.Generic;
using NarrativeEchoes.LLM;
using NarrativeEchoes.Narrative;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 结局面板的只读数据目录：提供三个结局的标题与结语描述，
    /// 以及基于当前 GameContext 的结局达成数量与名称列表。
    /// 不持有游戏状态，不读写存档，不提供跨存档解锁统计。
    /// </summary>
    public static class EndingSummaryCatalog
    {
        // 描述依据 NG_DuskCourt_Endings.asset 中 dialogue_* 收束对白提炼。
        private const string SealDescription =
            "三道锁链合拢，所有记忆被完好冻结——安全、有序，却再没有人能决定自己的记忆。" +
            "提灯里的光暗下去，四盏留声灯在暮色里一齐噤声。";

        private const string RestartDescription =
            "三把钥匙同时转动，回响树重新运转，所有真实记录重新流通——" +
            "居民重获事实，也必须重新承受曾被隐藏的疼痛。" +
            "芽在光里睁开眼，终于能自己决定要不要记住这一夜。";

        private const string RetellDescription =
            "提灯亮起，四份证词被并排安放在灯下——三票、一封存、一个不再完整的孩子，" +
            "终于被完整地讲了出来。" +
            "小回声不再作为证据被保存，而成为能继续改写自己故事的守护者。";

        private static readonly IReadOnlyList<string> EmptyNames =
            Array.AsReadOnly(new string[0]);

        /// <summary>
        /// 查询结局的标题与结语描述。未知或空 EndingId 返回 false，
        /// 不把未知 ID 原样交给调用方展示。
        /// </summary>
        public static bool TryGet(
            string endingId,
            out string title,
            out string description)
        {
            switch (endingId)
            {
                case DuskCourtEndingPalette.SealEndingId:
                    title = GameContextFormatter.EndingSealDisplayName;
                    description = SealDescription;
                    return true;
                case DuskCourtEndingPalette.RestartEndingId:
                    title = GameContextFormatter.EndingRestartDisplayName;
                    description = RestartDescription;
                    return true;
                case DuskCourtEndingPalette.RetellEndingId:
                    title = GameContextFormatter.EndingRetellDisplayName;
                    description = RetellDescription;
                    return true;
                default:
                    title = string.Empty;
                    description = string.Empty;
                    return false;
            }
        }

        /// <summary>
        /// 统计当前 GameContext 中已达成的结局数量（0～3）。
        /// 只读取三个结局变量，不修改上下文；context 为空时返回 0。
        /// </summary>
        public static int GetReachedEndingCount(GameContext context)
        {
            if (context == null)
                return 0;

            int count = 0;

            for (int i = 0; i < PromptBuilder.EndingStoryVariableKeys.Count; i++)
            {
                if (IsReached(context, PromptBuilder.EndingStoryVariableKeys[i]))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// 按固定顺序（封存核心、重启回声、共述回声）返回已达成结局的中文名称。
        /// 返回只读集合，调用方无法通过修改集合影响目录内部数据；
        /// context 为空时返回空集合，不修改上下文。
        /// </summary>
        public static IReadOnlyList<string> GetReachedEndingNames(
            GameContext context)
        {
            if (context == null)
                return EmptyNames;

            List<string> names = new List<string>();

            for (int i = 0; i < PromptBuilder.EndingStoryVariableKeys.Count; i++)
            {
                string key = PromptBuilder.EndingStoryVariableKeys[i];

                if (IsReached(context, key))
                {
                    names.Add(GetDisplayName(key));
                }
            }

            return names.AsReadOnly();
        }

        private static bool IsReached(GameContext context, string variableKey)
        {
            return context.TryGetStoryVariable(variableKey, out int value) &&
                value != 0;
        }

        private static string GetDisplayName(string variableKey)
        {
            switch (variableKey)
            {
                case PromptBuilder.EndingSealReachedKey:
                    return GameContextFormatter.EndingSealDisplayName;
                case PromptBuilder.EndingRestartReachedKey:
                    return GameContextFormatter.EndingRestartDisplayName;
                case PromptBuilder.EndingRetellReachedKey:
                    return GameContextFormatter.EndingRetellDisplayName;
                default:
                    return string.Empty;
            }
        }
    }
}
