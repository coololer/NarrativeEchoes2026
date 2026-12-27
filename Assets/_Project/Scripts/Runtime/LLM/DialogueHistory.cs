using System.Collections.Generic;
using System.Threading;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// 管理各 NPC 独立的对话历史。
    /// 每名 NPC 最多保留最近 6 轮对话。
    /// 一轮由一条玩家消息和一条 NPC 回复组成；
    /// 尚未收到回复的玩家消息也占用一轮。
    /// </summary>
    public sealed class DialogueHistory
    {
        public const int MaxTurns = 6;

        private sealed class DialogueTurn
        {
            public LLMMessage UserMessage { get; }
            public LLMMessage AssistantMessage { get; private set; }

            public bool HasAssistantReply =>
                AssistantMessage != null;

            public DialogueTurn(string userContent)
            {
                UserMessage = LLMMessage.User(userContent);
            }

            public bool TrySetAssistantReply(string content)
            {
                if (HasAssistantReply ||
                    string.IsNullOrWhiteSpace(content))
                {
                    return false;
                }

                AssistantMessage = LLMMessage.Assistant(content);
                return true;
            }
        }

        private readonly object _syncRoot = new object();

        private readonly Dictionary<string, List<DialogueTurn>>
            _historyByNpc =
                new Dictionary<string, List<DialogueTurn>>();

        /// <summary>
        /// 原子添加一轮完整对话。
        /// 如果取消先于提交被观察到，则不会写入任何消息。
        /// </summary>
        public bool TryAddCompletedTurn(
            string npcId,
            string userContent,
            string assistantContent,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(npcId) ||
                string.IsNullOrWhiteSpace(userContent) ||
                string.IsNullOrWhiteSpace(assistantContent))
            {
                return false;
            }

            lock (_syncRoot)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return false;
                }

                npcId = npcId.Trim();

                List<DialogueTurn> turns =
                    GetOrCreateTurns(npcId);

                DialogueTurn turn =
                    new DialogueTurn(userContent.Trim());

                if (!turn.TrySetAssistantReply(
                    assistantContent.Trim()))
                {
                    return false;
                }

                turns.Add(turn);
                TrimOldestTurns(turns);

                return true;
            }
        }

        /// <summary>
        /// 添加一条玩家消息，开启新的一轮对话。
        /// 保留此 API 以兼容已有调用。
        /// </summary>
        public bool AddUserMessage(string npcId, string content)
        {
            if (string.IsNullOrWhiteSpace(npcId) ||
                string.IsNullOrWhiteSpace(content))
            {
                return false;
            }

            lock (_syncRoot)
            {
                npcId = npcId.Trim();

                List<DialogueTurn> turns =
                    GetOrCreateTurns(npcId);

                turns.Add(new DialogueTurn(content.Trim()));

                TrimOldestTurns(turns);

                return true;
            }
        }

        /// <summary>
        /// 为该 NPC 最近一轮尚未回复的玩家消息添加回复。
        /// 不允许在没有玩家消息时单独添加 NPC 回复。
        /// 保留此 API 以兼容已有调用。
        /// </summary>
        public bool AddAssistantMessage(string npcId, string content)
        {
            if (string.IsNullOrWhiteSpace(npcId) ||
                string.IsNullOrWhiteSpace(content))
            {
                return false;
            }

            lock (_syncRoot)
            {
                npcId = npcId.Trim();

                if (!_historyByNpc.TryGetValue(
                    npcId,
                    out List<DialogueTurn> turns))
                {
                    return false;
                }

                if (turns.Count == 0)
                {
                    return false;
                }

                DialogueTurn latestTurn =
                    turns[turns.Count - 1];

                return latestTurn.TrySetAssistantReply(
                    content.Trim());
            }
        }

        /// <summary>
        /// 获取指定 NPC 的历史消息快照。
        /// </summary>
        public IReadOnlyList<LLMMessage> GetMessages(string npcId)
        {
            List<LLMMessage> messages =
                new List<LLMMessage>();

            if (string.IsNullOrWhiteSpace(npcId))
            {
                return messages;
            }

            lock (_syncRoot)
            {
                npcId = npcId.Trim();

                if (!_historyByNpc.TryGetValue(
                    npcId,
                    out List<DialogueTurn> turns))
                {
                    return messages;
                }

                foreach (DialogueTurn turn in turns)
                {
                    messages.Add(turn.UserMessage);

                    if (turn.HasAssistantReply)
                    {
                        messages.Add(turn.AssistantMessage);
                    }
                }
            }

            return messages;
        }

        /// <summary>
        /// 清除指定 NPC 的全部历史。
        /// </summary>
        public void ClearNpc(string npcId)
        {
            if (string.IsNullOrWhiteSpace(npcId))
            {
                return;
            }

            lock (_syncRoot)
            {
                _historyByNpc.Remove(npcId.Trim());
            }
        }

        /// <summary>
        /// 清除所有 NPC 的历史。
        /// </summary>
        public void ClearAll()
        {
            lock (_syncRoot)
            {
                _historyByNpc.Clear();
            }
        }

        /// <summary>
        /// 获取某名 NPC 的历史轮数。
        /// </summary>
        public int GetTurnCount(string npcId)
        {
            if (string.IsNullOrWhiteSpace(npcId))
            {
                return 0;
            }

            lock (_syncRoot)
            {
                if (!_historyByNpc.TryGetValue(
                    npcId.Trim(),
                    out List<DialogueTurn> turns))
                {
                    return 0;
                }

                return turns.Count;
            }
        }

        // 以下辅助方法只允许在持有 _syncRoot 时调用。

        private List<DialogueTurn> GetOrCreateTurns(string npcId)
        {
            if (_historyByNpc.TryGetValue(
                npcId,
                out List<DialogueTurn> turns))
            {
                return turns;
            }

            turns = new List<DialogueTurn>();
            _historyByNpc.Add(npcId, turns);

            return turns;
        }

        private static void TrimOldestTurns(List<DialogueTurn> turns)
        {
            while (turns.Count > MaxTurns)
            {
                turns.RemoveAt(0);
            }
        }
    }
}