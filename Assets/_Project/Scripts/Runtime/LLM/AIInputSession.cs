using System;
using System.Threading;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// AI 对话面板的会话与请求生命周期状态（纯 C#，不依赖 Unity UI 与网络）。
    ///
    /// 负责：当前 NPC、面板开合、请求代次、取消令牌源与“是否正在请求”的判定。
    /// 约束：同一时刻只允许一个请求在途；切换 NPC、关闭面板或取消都会让旧请求作废；
    /// 旧请求既不能更新 UI（IsCurrent 为 false），也不能解锁新请求的占用（EndRequest 返回 false）。
    /// </summary>
    public sealed class AIInputSession : IDisposable
    {
        private readonly DialogueRequestGeneration _generation =
            new DialogueRequestGeneration();

        private CancellationTokenSource _requestCts;
        private NPCDialogueData _currentNpc;
        private bool _isRequesting;
        private bool _isOpen;
        private bool _disposed;

        /// <summary>当前正在交谈的 NPC；面板关闭时为 null。</summary>
        public NPCDialogueData CurrentNpc => _currentNpc;

        /// <summary>是否有请求正在等待回复。</summary>
        public bool IsRequesting => _isRequesting;

        /// <summary>对话面板是否处于打开状态。</summary>
        public bool IsOpen => _isOpen;

        /// <summary>会话是否已释放；释放后拒绝一切新操作。</summary>
        public bool IsDisposed => _disposed;

        /// <summary>
        /// 打开指定 NPC 的对话；此前在途的请求会被取消并作废。
        /// 返回 true 表示本次调用使面板从关闭变为打开（用于只发布一次打开事件）。
        /// </summary>
        public bool Open(NPCDialogueData npc)
        {
            if (_disposed || npc == null)
            {
                return false;
            }

            CancelRequest();

            _currentNpc = npc;

            if (_isOpen)
            {
                return false;
            }

            _isOpen = true;
            return true;
        }

        /// <summary>
        /// 关闭当前对话并取消在途请求。
        /// 返回 true 表示关闭前处于打开状态（用于发布中止事件）。
        /// </summary>
        public bool Close()
        {
            CancelRequest();

            _currentNpc = null;

            if (!_isOpen)
            {
                return false;
            }

            _isOpen = false;
            return true;
        }

        /// <summary>
        /// 尝试为当前 NPC 发起一次请求。
        /// 会话已释放、面板未打开、没有当前 NPC，或已有请求在途时返回 false（并发拒绝）。
        /// </summary>
        public bool TryBeginRequest(out AIRequestLease lease)
        {
            lease = null;

            if (_disposed || !_isOpen || _currentNpc == null || _isRequesting)
            {
                return false;
            }

            int generation = _generation.BeginRequest();
            CancellationTokenSource source = new CancellationTokenSource();

            _requestCts = source;
            _isRequesting = true;

            lease = new AIRequestLease(generation, _currentNpc, source);
            return true;
        }

        /// <summary>
        /// 判断请求租约是否仍拥有当前 UI 与降级逻辑的操作权。
        /// 已释放、已取消、被新请求顶替、切换/关闭 NPC 后均返回 false。
        /// 表现层据此决定是否展示回复或触发本地降级：取消后为 false，所以不会误降级。
        /// </summary>
        public bool IsCurrent(AIRequestLease lease)
        {
            return !_disposed &&
                   lease != null &&
                   _generation.IsCurrent(lease.Generation) &&
                   !lease.Token.IsCancellationRequested &&
                   ReferenceEquals(lease.Npc, _currentNpc);
        }

        /// <summary>
        /// 请求结束（成功 / 失败 / 取消）时释放它对“正在请求”状态的占用。
        /// 只有仍然有效的请求才能解锁；旧请求返回 false，不会影响新请求。
        /// </summary>
        public bool EndRequest(AIRequestLease lease)
        {
            if (_disposed || lease == null)
            {
                return false;
            }

            if (!_generation.IsCurrent(lease.Generation) ||
                !ReferenceEquals(lease.Npc, _currentNpc))
            {
                return false;
            }

            if (ReferenceEquals(_requestCts, lease.Source))
            {
                _requestCts = null;
            }

            _isRequesting = false;
            return true;
        }

        /// <summary>
        /// 取消当前在途请求并使所有已分配代次失效。
        /// 不关闭面板、不清除当前 NPC。返回 true 表示确实存在被取消的请求。
        /// </summary>
        public bool CancelRequest()
        {
            // 先递增代次，保证旧请求立即失去操作权（即使取消回调同步重入）。
            _generation.Invalidate();

            CancellationTokenSource requestCts = _requestCts;
            _requestCts = null;
            _isRequesting = false;

            if (requestCts == null)
            {
                return false;
            }

            try
            {
                requestCts.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // 取消令牌源已随请求结束被租约释放，说明已无在途请求。
            }

            return true;
        }

        /// <summary>
        /// 使会话永久失效：取消在途请求并拒绝后续所有操作。
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            CancelRequest();

            _disposed = true;
            _currentNpc = null;
            _isOpen = false;
        }
    }
}
