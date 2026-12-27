using System.Collections.Generic;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// 离线对话降级提供者。
    /// 当 AI 请求失败、超时或解析失败时，按 NPC 轮换返回预设备用回复，
    /// 不访问网络，也不修改任何游戏状态。
    /// </summary>
    public sealed class FallbackDialogueProvider
    {
        private readonly Dictionary<string, int> _nextIndexByNpc =
            new Dictionary<string, int>();

        /// <summary>
        /// 为指定 NPC 取下一条备用回复。
        /// 同一条回复不会连续重复，回复用尽后从头轮换。
        /// 没有可用回复时返回空字符串。
        /// </summary>
        public string GetFallbackReply(
            string npcId,
            IReadOnlyList<string> replies)
        {
            if (replies == null || replies.Count == 0)
            {
                return string.Empty;
            }

            string key = string.IsNullOrWhiteSpace(npcId)
                ? string.Empty
                : npcId.Trim();

            int startIndex;

            if (!_nextIndexByNpc.TryGetValue(key, out startIndex) ||
                startIndex < 0 ||
                startIndex >= replies.Count)
            {
                startIndex = 0;
            }

            for (int offset = 0; offset < replies.Count; offset++)
            {
                int index = (startIndex + offset) % replies.Count;
                string reply = replies[index];

                if (string.IsNullOrWhiteSpace(reply))
                {
                    continue;
                }

                _nextIndexByNpc[key] = (index + 1) % replies.Count;
                return reply.Trim();
            }

            return string.Empty;
        }
    }
}
