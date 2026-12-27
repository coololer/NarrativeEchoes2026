using System;
using System.Threading;
using System.Threading.Tasks;
using NarrativeEchoes.Narrative;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// AI 对话服务层。
    ///
    /// 负责连接 PromptBuilder、LLMClient、
    /// LLMResponseParser 和 DialogueHistory。
    ///
    /// 只生成 NPC 对话结果，不执行任何游戏事件，
    /// 不修改玩家属性、背包、任务或剧情变量。
    /// </summary>
    public sealed class LLMDialogueService : IDisposable
    {
        private readonly LLMConfig _config;
        private readonly LLMClient _client;
        private readonly PromptBuilder _promptBuilder;
        private readonly DialogueHistory _history;

        private bool _disposed;

        public LLMDialogueService(
            LLMConfig config,
            DialogueHistory history,
            PromptBuilder promptBuilder = null)
        {
            _config = config ??
                throw new ArgumentNullException(nameof(config));

            _history = history ??
                throw new ArgumentNullException(nameof(history));

            _promptBuilder = promptBuilder ?? new PromptBuilder();

            _client = new LLMClient(_config);
        }

        /// <summary>
        /// 向指定 NPC 发送玩家输入，并获取结构化对话结果。
        /// 只有成功解析后，才提交本轮对话历史。
        /// </summary>
        public async Task<LLMDialogueResponse> SendDialogueAsync(
            NPCDialogueData npc,
            GameContext context,
            string playerInput,
            CancellationToken cancellationToken = default)
        {
            ThrowIfDisposed();

            cancellationToken.ThrowIfCancellationRequested();

            if (npc == null)
            {
                throw new ArgumentNullException(nameof(npc));
            }

            if (!npc.Validate(out string npcError))
            {
                throw new ArgumentException(
                    $"NPC 配置无效：{npcError}",
                    nameof(npc));
            }

            if (string.IsNullOrWhiteSpace(playerInput))
            {
                throw new ArgumentException(
                    "玩家输入不能为空。",
                    nameof(playerInput));
            }

            string normalizedInput = playerInput.Trim();

            // 1. 构建消息。
            var messages = _promptBuilder.BuildMessages(
                npc,
                context,
                _history,
                normalizedInput);

            // 2. 创建请求。
            LLMRequest request = new LLMRequest
            {
                Model = _config.Model,
                Messages = messages,
                Temperature = _config.Temperature,
                MaxTokens = _config.MaxTokens,
                // 要求服务端强制 JSON 输出，防止模型只回纯文本导致解析失败
                ResponseFormat = LLMResponseFormat.JsonObject()
            };

            // 3. 发送 HTTP 请求。
            LLMResponse httpResponse = await _client.SendAsync(
                request,
                cancellationToken).ConfigureAwait(false);

            cancellationToken.ThrowIfCancellationRequested();

            // 4. 提取模型返回的 JSON 内容。
            if (httpResponse == null ||
                !httpResponse.TryGetContent(out string content))
            {
                throw new InvalidOperationException(
                    "LLM 响应中没有可用的对话内容。");
            }

            // 5. 解析结构化对话结果。
            if (!LLMResponseParser.TryParse(
                content,
                out LLMDialogueResponse dialogueResponse,
                out string parseError))
            {
                throw new InvalidOperationException(
                    $"LLM 对话结果解析失败：{parseError}");
            }

            cancellationToken.ThrowIfCancellationRequested();

            // 6. 请求成功且解析成功后，才保存历史。
            bool userAdded = _history.AddUserMessage(
                npc.NpcId,
                normalizedInput);

            if (!userAdded)
            {
                throw new InvalidOperationException(
                    "无法保存玩家对话历史。");
            }

            bool assistantAdded = _history.AddAssistantMessage(
                npc.NpcId,
                dialogueResponse.Text);

            if (!assistantAdded)
            {
                throw new InvalidOperationException(
                    "无法保存 NPC 对话历史。");
            }

            return dialogueResponse;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _client.Dispose();
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(
                    nameof(LLMDialogueService));
            }
        }
    }
}