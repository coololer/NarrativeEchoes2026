using System;
using System.Threading;
using System.Threading.Tasks;
using NarrativeEchoes.Core;
using NarrativeEchoes.Narrative;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// AI 对话 UI 表现层。
    /// 负责输入、请求生命周期和结果展示。
    /// 不负责修改游戏状态或执行剧情事件。
    /// </summary>
    public sealed class AIInputPresenter : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private NarrativePresenter _narrativePresenter;

        [Header("AI Dialogue Panel")]
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _speakerText;
        [SerializeField] private TMP_Text _replyText;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private TMP_InputField _inputField;
        [SerializeField] private Button _sendButton;
        [SerializeField] private Button _cancelButton;
        [SerializeField] private Button _closeButton;

        [Header("LLM Configuration")]
        [SerializeField] private bool _loadConfigOnAwake = true;

        private LLMDialogueService _dialogueService;
        private NPCDialogueData _currentNpc;
        private readonly FallbackDialogueProvider _fallbackProvider =
            new FallbackDialogueProvider();

        private CancellationTokenSource _requestCts;

        // 每次请求启动或失效时递增。
        // 旧请求只能操作属于自己的请求资源，不能修改新请求 UI。
        private readonly DialogueRequestGeneration _requestGeneration =
            new DialogueRequestGeneration();
        private bool _isRequesting;
        private bool _isOpen;
        private bool _isInitialized;
        private bool _disposed;

        private void Awake()
        {
            if (_panel != null)
            {
                _panel.SetActive(false);
            }

            if (_sendButton != null)
            {
                _sendButton.onClick.AddListener(OnSendClicked);
            }

            if (_cancelButton != null)
            {
                _cancelButton.onClick.AddListener(CancelRequest);
            }

            if (_loadConfigOnAwake)
            {
                InitializeService();
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<AIDialogueRequestedEvent>(
                OnAIDialogueRequested);

            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(CloseDialogue);
            }
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<AIDialogueRequestedEvent>(
                OnAIDialogueRequested);

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(CloseDialogue);
            }
        }

        private void OnDestroy()
        {
            if (_sendButton != null)
            {
                _sendButton.onClick.RemoveListener(OnSendClicked);
            }

            if (_cancelButton != null)
            {
                _cancelButton.onClick.RemoveListener(CancelRequest);
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(CloseDialogue);
            }

            CancelRequest();

            _disposed = true;

            if (_dialogueService != null)
            {
                _dialogueService.Dispose();
                _dialogueService = null;
            }
        }

        /// <summary>
        /// 初始化 AI 对话服务。
        /// </summary>
        public bool InitializeService()
        {
            if (_isInitialized)
            {
                return true;
            }

            if (!LLMConfig.TryLoad(
                out LLMConfig config,
                out string error))
            {
                SetStatus(error);
                Debug.LogWarning(
                    $"[AIInputPresenter] LLM 配置加载失败：{error}",
                    this);
                return false;
            }

            try
            {
                _dialogueService = new LLMDialogueService(
                    config,
                    new DialogueHistory());

                _isInitialized = true;
                SetStatus("AI 对话服务已就绪。");
                return true;
            }
            catch (Exception exception)
            {
                SetStatus("AI 服务初始化失败。");
                Debug.LogException(exception, this);
                return false;
            }
        }

        private void OnAIDialogueRequested(AIDialogueRequestedEvent evt)
        {
            if (evt.NpcData == null)
            {
                Debug.LogWarning(
                    "[AIInputPresenter] 收到空的 NPC 人设数据。",
                    this);
                return;
            }

            OpenDialogue(evt.NpcData);
        }

        /// <summary>
        /// 打开指定 NPC 的 AI 对话面板。
        /// </summary>
        public void OpenDialogue(NPCDialogueData npc)
        {
            if (_disposed || npc == null)
            {
                return;
            }

            // 无论当前是否正在请求，都让之前的请求代次失效。
            CancelRequest();

            if (!npc.Validate(out string error))
            {
                SetStatus($"NPC 配置无效：{error}");
                return;
            }

            _currentNpc = npc;

            if (_speakerText != null)
            {
                _speakerText.text = npc.NpcName;
            }

            if (_replyText != null)
            {
                _replyText.text = npc.InitialGreeting;
            }

            if (_inputField != null)
            {
                _inputField.text = string.Empty;
                _inputField.interactable = true;
            }

            if (_panel != null)
            {
                _panel.SetActive(true);
            }

            SetStatus(_isInitialized
                ? "可以开始交谈。"
                : "AI 服务尚未就绪，请检查配置。");

            UpdateButtons();

            // 只在面板真正打开时发布一次。
            if (_panel != null && !_isOpen)
            {
                _isOpen = true;
                EventBus.Raise(new DialogueOpenedEvent());
            }
        }

        /// <summary>
        /// 关闭 AI 对话面板。
        /// 不发布 DialogueClosedEvent，避免误推进 TalkToNPC 任务。
        /// </summary>
        public void CloseDialogue()
        {
            CancelRequest();

            _currentNpc = null;

            if (_isOpen)
            {
                _isOpen = false;
                EventBus.Raise(new DialogueAbortedEvent());
            }

            if (_panel != null)
            {
                _panel.SetActive(false);
            }
        }

        private void OnSendClicked()
        {
            if (_disposed || _isRequesting)
            {
                return;
            }

            if (_currentNpc == null)
            {
                SetStatus("当前没有正在交谈的 NPC。");
                return;
            }

            if (_inputField == null)
            {
                SetStatus("输入框未配置。");
                return;
            }

            string playerInput = _inputField.text;

            if (string.IsNullOrWhiteSpace(playerInput))
            {
                SetStatus("请输入对话内容。");
                return;
            }

            if (!_isInitialized && !InitializeService())
            {
                // AI 服务不可用时仍能通过本地备用回复继续对话。
                ShowFallbackReply(_currentNpc);
                return;
            }

            _ = SendDialogueAsync(playerInput.Trim());
        }

        private async Task SendDialogueAsync(string playerInput)
        {
            if (_narrativePresenter == null)
            {
                Debug.LogWarning(
                    "[AIInputPresenter] 未配置 NarrativePresenter。",
                    this);
                ShowFallbackReply(_currentNpc);
                return;
            }

            if (!_narrativePresenter.TryGetGameContext(
                out GameContext context))
            {
                Debug.LogWarning(
                    "[AIInputPresenter] 无法获取当前游戏上下文。",
                    this);
                ShowFallbackReply(_currentNpc);
                return;
            }

            NPCDialogueData requestNpc = _currentNpc;

            // 为本次请求分配唯一代次和独立 CTS。
            int requestGeneration = _requestGeneration.BeginRequest();
            var requestCts = new CancellationTokenSource();
            CancellationToken token = requestCts.Token;

            _requestCts = requestCts;
            _isRequesting = true;

            if (_inputField != null)
            {
                _inputField.interactable = false;
            }

            UpdateButtons();
            SetStatus("正在等待 NPC 回复……");

            try
            {
                LLMDialogueResponse response =
                    await _dialogueService.SendDialogueAsync(
                        requestNpc,
                        context,
                        playerInput,
                        token);

                // 只有当前有效请求可以更新 UI。
                if (!IsCurrentRequest(
                    requestGeneration,
                    requestNpc,
                    token))
                {
                    return;
                }

                if (_replyText != null)
                {
                    _replyText.text = response.Text;
                }

                SetStatus(
                    $"NPC 情绪：{response.Emotion}，" +
                    $"好感变化建议：{response.FavorabilityDelta}");
            }
            catch (OperationCanceledException)
            {
                // 主动取消时界面已由 CancelRequest 处理，
                // 这里只吞掉取消异常，不能触发失败降级。
            }
            catch (Exception exception)
            {
                if (IsCurrentRequest(
                    requestGeneration,
                    requestNpc,
                    token))
                {
                    Debug.LogWarning(
                        $"[AIInputPresenter] {exception.Message}",
                        this);

                    // 超时、断网、服务端错误或解析失败均降级为本地回复。
                    ShowFallbackReply(requestNpc);
                }
            }
            finally
            {
                // 只释放本次请求创建的 CTS。
                // 不操作其他请求的 CancellationTokenSource。
                requestCts.Dispose();

                // 旧请求的 finally 不允许解锁新请求的 UI。
                if (_requestGeneration.IsCurrent(requestGeneration) &&
                    !_disposed &&
                    requestNpc == _currentNpc)
                {
                    if (ReferenceEquals(_requestCts, requestCts))
                    {
                        _requestCts = null;
                    }

                    _isRequesting = false;

                    if (_inputField != null)
                    {
                        _inputField.interactable = true;
                    }

                    UpdateButtons();
                }
            }
        }

        /// <summary>
        /// 使用 NPC 配置的本地备用回复完成一次降级展示。
        /// 不写入对话历史，也不修改任何游戏状态。
        /// </summary>
        private void ShowFallbackReply(NPCDialogueData npc)
        {
            string fallback = npc == null
                ? string.Empty
                : _fallbackProvider.GetFallbackReply(
                    npc.NpcId,
                    npc.FallbackReplies);

            if (string.IsNullOrEmpty(fallback))
            {
                SetStatus("AI 服务不可用，且未配置本地备用回复。");
                return;
            }

            if (_replyText != null)
            {
                _replyText.text = fallback;
            }

            SetStatus("AI 服务不可用，已切换为本地回复。");
        }

        /// <summary>
        /// 判断请求是否仍然拥有当前 UI 的操作权。
        /// </summary>
        private bool IsCurrentRequest(
            int requestGeneration,
            NPCDialogueData requestNpc,
            CancellationToken token)
        {
            return !_disposed &&
                   _requestGeneration.IsCurrent(requestGeneration) &&
                   !token.IsCancellationRequested &&
                   requestNpc == _currentNpc;
        }

        /// <summary>
        /// 取消当前请求，使当前请求代次立即失效。
        /// 不关闭对话面板。
        /// </summary>
        public void CancelRequest()
        {
            // 立即使所有旧请求失去 UI 操作权。
            _requestGeneration.Invalidate();

            CancellationTokenSource requestCts = _requestCts;
            _requestCts = null;

            if (requestCts != null)
            {
                // CTS 由对应请求自己的 finally 释放。
                requestCts.Cancel();

                // 被取消的旧请求不会再更新界面，
                // 因此取消后的最终状态由这里负责。
                SetStatus("对话请求已取消。");
            }

            _isRequesting = false;

            if (_inputField != null)
            {
                _inputField.interactable = true;
            }

            UpdateButtons();
        }

        private void UpdateButtons()
        {
            if (_sendButton != null)
            {
                _sendButton.interactable =
                    !_isRequesting && _currentNpc != null;
            }

            if (_cancelButton != null)
            {
                _cancelButton.interactable = _isRequesting;
            }
        }

        private void SetStatus(string message)
        {
            if (_statusText != null)
            {
                _statusText.text = message ?? string.Empty;
            }
        }
    }
}