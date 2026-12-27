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

        private CancellationTokenSource _requestCts;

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

        /// <summary>
        /// 响应 NPC 交互入口的 AI 对话请求，打开对应人设的面板。
        /// </summary>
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
        /// 由 NPC 交互入口通过 AIDialogueRequestedEvent 触发。
        /// </summary>
        public void OpenDialogue(NPCDialogueData npc)
        {
            if (_disposed || npc == null)
            {
                return;
            }

            if (_isRequesting)
            {
                CancelRequest();
            }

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

            // 只在面板真正打开时发布一次，锁定玩家移动与交互；
            // 重复发送消息不重复发布。
            if (_panel != null && !_isOpen)
            {
                _isOpen = true;
                EventBus.Raise(new DialogueOpenedEvent());
            }
        }

        /// <summary>
        /// 关闭 AI 对话面板。
        /// 发布 DialogueAbortedEvent 只恢复玩家输入，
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
                SetStatus("AI 服务未就绪，请检查配置。");
                return;
            }

            _ = SendDialogueAsync(playerInput.Trim());
        }

        private async Task SendDialogueAsync(string playerInput)
        {
            if (_narrativePresenter == null)
            {
                SetStatus("NarrativePresenter 未配置。");
                return;
            }

            if (!_narrativePresenter.TryGetGameContext(
                out GameContext context))
            {
                SetStatus("无法获取当前游戏上下文。");
                return;
            }

            NPCDialogueData requestNpc = _currentNpc;

            _requestCts = new CancellationTokenSource();
            CancellationToken token = _requestCts.Token;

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

                // await 恢复到 Unity 主线程后再操作 UI。
                if (_disposed ||
                    token.IsCancellationRequested ||
                    requestNpc != _currentNpc)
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
                if (!_disposed && requestNpc == _currentNpc)
                {
                    SetStatus("对话请求已取消。");
                }
            }
            catch (Exception exception)
            {
                if (!_disposed && requestNpc == _currentNpc)
                {
                    SetStatus("AI 请求失败，请稍后重试。");
                    Debug.LogWarning(
                        $"[AIInputPresenter] {exception.Message}",
                        this);
                }
            }
            finally
            {
                if (_requestCts != null &&
                    _requestCts.Token == token)
                {
                    _requestCts.Dispose();
                    _requestCts = null;
                }

                if (!_disposed && requestNpc == _currentNpc)
                {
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
        /// 取消当前请求。
        /// </summary>
        public void CancelRequest()
        {
            if (_requestCts == null)
            {
                return;
            }

            _requestCts.Cancel();
            SetStatus("正在取消请求……");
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