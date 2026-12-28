using System;
using System.Threading;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// 一次 AI 对话请求的租约：持有本次请求的代次、目标 NPC 与取消令牌源。
    /// 取消令牌源由租约负责释放（请求的 finally 中 Dispose），
    /// 会话只持有引用用于请求取消，不越权释放。
    /// </summary>
    public sealed class AIRequestLease : IDisposable
    {
        private readonly CancellationTokenSource _source;
        private readonly CancellationToken _token;
        private bool _disposed;

        internal AIRequestLease(
            int generation,
            NPCDialogueData npc,
            CancellationTokenSource source)
        {
            Generation = generation;
            Npc = npc;
            _source = source;
            // 提前缓存令牌：令牌值本身在取消源释放后仍可安全查询。
            _token = source.Token;
        }

        /// <summary>请求代次，用于判断是否被新请求或取消作废。</summary>
        public int Generation { get; }

        /// <summary>请求发起时锁定的 NPC。</summary>
        public NPCDialogueData Npc { get; }

        /// <summary>本次请求使用的取消令牌。</summary>
        public CancellationToken Token => _token;

        internal CancellationTokenSource Source => _source;

        /// <summary>
        /// 释放本次请求独占的取消令牌源；重复调用安全。
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _source.Dispose();
        }
    }
}
