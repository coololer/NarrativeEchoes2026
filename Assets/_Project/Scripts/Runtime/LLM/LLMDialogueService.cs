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
    ///
    /// 多轮历史默认把助手回复序列化为标准化 JSON 写入 DialogueHistory，
    /// 使后续请求中的 assistant 历史与输出契约保持一致；
    /// 确需旧行为时可通过 assistantHistoryFormat 显式改为纯文本。
    /// </summary>
    public sealed class LLMDialogueService : IDisposable
    {
        private readonly LLMConfig _config;
        private readonly LLMClient _client;
        private readonly PromptBuilder _promptBuilder;
        private readonly DialogueHistory _history;
        private readonly bool _ownsClient;
        private readonly AssistantHistoryFormat _assistantHistoryFormat;

        private bool _disposed;

        /// <summary>
        /// 使用服务自建的 LLMClient。
        /// 服务拥有该客户端，Dispose 时会一并释放。
        /// </summary>
        public LLMDialogueService(
            LLMConfig config,
            DialogueHistory history,
            PromptBuilder promptBuilder = null,
            AssistantHistoryFormat assistantHistoryFormat =
                AssistantHistoryFormat.StructuredJson)
        {
            _config = config ??
                throw new ArgumentNullException(nameof(config));

            _history = history ??
                throw new ArgumentNullException(nameof(history));

            _promptBuilder = promptBuilder ?? new PromptBuilder();
            _assistantHistoryFormat =
                ValidateHistoryFormat(assistantHistoryFormat);

            _client = new LLMClient(_config);
            _ownsClient = true;
        }

        /// <summary>
        /// 使用外部注入的 LLMClient 创建对话服务，便于测试替换传输层。
        /// 默认 ownsClient=false：Dispose 只标记服务失效，不释放外部客户端；
        /// 只有调用方显式传入 ownsClient=true 时才由服务负责释放。
        /// </summary>
        public LLMDialogueService(
            LLMConfig config,
            DialogueHistory history,
            LLMClient client,
            PromptBuilder promptBuilder = null,
            bool ownsClient = false,
            AssistantHistoryFormat assistantHistoryFormat =
                AssistantHistoryFormat.StructuredJson)
        {
            _config = config ??
                throw new ArgumentNullException(nameof(config));

            _history = history ??
                throw new ArgumentNullException(nameof(history));

            _client = client ??
                throw new ArgumentNullException(nameof(client));

            _promptBuilder = promptBuilder ?? new PromptBuilder();
            _ownsClient = ownsClient;
            _assistantHistoryFormat =
                ValidateHistoryFormat(assistantHistoryFormat);
        }

        /// <summary>
        /// 向指定 NPC 发送玩家输入，并获取结构化对话结果。
        /// 只有成功解析且未被取消，才原子提交本轮历史。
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

            cancellationToken.ThrowIfCancellationRequested();

            // 2. 创建请求。
            // useJsonMode=false 时不携带 response_format，
            // 兼容不支持该参数的服务；Prompt 仍要求模型输出 JSON。
            LLMRequest request = new LLMRequest
            {
                Model = _config.Model,
                Messages = messages,
                Temperature = _config.Temperature,
                MaxTokens = _config.MaxTokens,
                ResponseFormat = _config.UseJsonMode
                    ? LLMResponseFormat.JsonObject()
                    : null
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

            // 6. 原子提交完整对话。
            // 玩家问题与 NPC 回复要么一起写入，要么都不写入。
            // 默认把助手回复按标准化 JSON 写入历史，让后续请求的少样本示例
            // 与系统提示的输出契约保持一致，降低小模型多轮后的格式漂移。
            string assistantHistoryContent =
                _assistantHistoryFormat ==
                AssistantHistoryFormat.StructuredJson
                    ? dialogueResponse.ToHistoryJson()
                    : dialogueResponse.Text;

            bool historyAdded = _history.TryAddCompletedTurn(
                npc.NpcId,
                normalizedInput,
                assistantHistoryContent,
                cancellationToken);

            if (!historyAdded)
            {
                // 如果失败是因为请求取消，保留取消语义，
                // 不把取消误报成历史保存错误。
                cancellationToken.ThrowIfCancellationRequested();

                throw new InvalidOperationException(
                    "无法原子保存本轮 NPC 对话历史。");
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

            // 只释放自己创建的客户端，避免误释放外部注入的共享实例。
            if (_ownsClient)
            {
                _client.Dispose();
            }
        }

        private static AssistantHistoryFormat ValidateHistoryFormat(
            AssistantHistoryFormat format)
        {
            if (format != AssistantHistoryFormat.StructuredJson &&
                format != AssistantHistoryFormat.PlainText)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(format),
                    format,
                    "未知的助手历史格式。");
            }

            return format;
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