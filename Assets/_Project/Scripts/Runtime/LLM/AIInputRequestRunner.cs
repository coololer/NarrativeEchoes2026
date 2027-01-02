using System;
using System.Threading.Tasks;
using NarrativeEchoes.Narrative;
using UnityEngine;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// 一次 AI 对话请求的执行协调器：获取上下文、占用会话租约、调用对话服务，
    /// 把回复或降级结果交给显示层，并在请求结束时归还租约。
    /// 不持有 MonoBehaviour；组件生命周期与事件发布仍由 AIInputPresenter 负责。
    /// </summary>
    internal sealed class AIInputRequestRunner
    {
        private readonly AIInputSession _session;
        private readonly AIInputPanelView _view;
        private readonly FallbackDialogueProvider _fallbackProvider;
        private readonly Func<GameContext> _contextProvider;
        private readonly Action _onRequestFinished;
        private readonly UnityEngine.Object _logContext;

        public AIInputRequestRunner(
            AIInputSession session,
            AIInputPanelView view,
            FallbackDialogueProvider fallbackProvider,
            Func<GameContext> contextProvider,
            Action onRequestFinished,
            UnityEngine.Object logContext)
        {
            _session = session;
            _view = view;
            _fallbackProvider = fallbackProvider;
            _contextProvider = contextProvider;
            _onRequestFinished = onRequestFinished;
            _logContext = logContext;
        }

        /// <summary>
        /// 使用 NPC 配置的本地备用回复完成一次降级展示。
        /// 不写入对话历史，也不修改任何游戏状态。返回是否成功展示。
        /// question 不为空时在回复上方附一行玩家提问，便于回看当前回复对应的问题。
        /// </summary>
        public bool ShowFallbackReply(NPCDialogueData npc, string question = null)
        {
            string fallback = npc == null
                ? string.Empty
                : _fallbackProvider.GetFallbackReply(
                    npc.NpcId,
                    npc.FallbackReplies);

            if (string.IsNullOrEmpty(fallback))
            {
                _view.SetStatus("AI 服务不可用，且未配置本地备用回复。");
                return false;
            }

            _view.ShowReply(fallback, question);
            _view.SetStatus("AI 服务不可用，已切换为本地回复。");
            return true;
        }

        /// <summary>
        /// 发送一次玩家输入；成功、失败、取消都不会修改游戏状态。
        /// 只有解析成功且请求仍然有效时才写入回复并清空输入框。
        /// </summary>
        public async Task RunAsync(
            LLMDialogueService service,
            NPCDialogueData requestNpc,
            string playerInput)
        {
            if (service == null)
            {
                if (ShowFallbackReply(requestNpc, playerInput)) _view.ClearInput();
                return;
            }

            GameContext context = _contextProvider != null
                ? _contextProvider()
                : null;

            if (context == null)
            {
                if (ShowFallbackReply(requestNpc, playerInput)) _view.ClearInput();
                return;
            }

            // 会话层负责并发拒绝：已有请求在途时返回 false。
            if (!_session.TryBeginRequest(out AIRequestLease lease))
            {
                return;
            }

            // 新请求开始即停止上一段回复的逐字动画。
            _view.StopTyping();
            _view.SetInputInteractable(false);
            _view.RefreshButtons(true, true);
            _view.SetStatus("正在等待 NPC 回复……");

            try
            {
                LLMDialogueResponse response =
                    await service.SendDialogueAsync(
                        lease.Npc,
                        context,
                        playerInput,
                        lease.Token);

                // 只有仍然有效的请求可以更新界面，旧请求静默丢弃。
                if (!_session.IsCurrent(lease)) return;

                _view.ShowReply(response.Text, playerInput);
                _view.ClearInput();
                _view.SetStatus(
                    $"NPC 情绪：{DialogueEmotionText.Describe(response.Emotion)}，" +
                    $"好感变化建议：{response.FavorabilityDelta}");
            }
            catch (OperationCanceledException)
            {
                // 主动取消、关闭面板或切换 NPC 时不触发降级，
                // 界面状态由对应的取消入口负责。
            }
            catch (Exception exception)
            {
                if (_session.IsCurrent(lease))
                {
                    Debug.LogWarning(
                        $"[AIInputPresenter] {exception.Message}",
                        _logContext);

                    // 超时、断网、服务端错误或解析失败均降级为本地回复。
                    if (ShowFallbackReply(requestNpc, playerInput)) _view.ClearInput();
                }
            }
            finally
            {
                // 只释放本次请求自己的取消令牌源，不触碰其他请求。
                lease.Dispose();

                // 旧请求的 finally 不会解锁新请求的界面。
                if (_session.EndRequest(lease))
                {
                    _view.SetInputInteractable(true);
                    _view.RefreshButtons(false, _session.CurrentNpc != null);

                    if (_onRequestFinished != null) _onRequestFinished();
                }
            }
        }
    }
}
