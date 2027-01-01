using System;
using NarrativeEchoes.Core;
using NarrativeEchoes.Narrative;
using NarrativeEchoes.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace NarrativeEchoes.LLM
{
    /// <summary>
    /// AI 对话 UI 表现层：把输入、按钮、键盘与面板显示接到会话和对话服务上。
    /// 会话状态与请求代次由 AIInputSession 管理，显示细节交给 AIInputPanelView，
    /// 请求执行交给 AIInputRequestRunner，逐字动画交给 DialogueTypewriter。
    /// 本类只做组件桥接，不修改游戏状态或执行剧情事件。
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
        [SerializeField] private DialogueTypewriter _typewriter;

        [Header("LLM Configuration")]
        [SerializeField] private bool _loadConfigOnAwake = true;

        private readonly AIInputSession _session = new AIInputSession();
        private readonly AIInputHotkeys _hotkeys = new AIInputHotkeys();
        private AIInputPanelView _view;
        private AIInputRequestRunner _runner;
        private LLMDialogueService _dialogueService;
        private bool _isInitialized;

        private void Awake()
        {
            _view = new AIInputPanelView(
                _panel,
                _speakerText,
                _replyText,
                _statusText,
                _inputField,
                _sendButton,
                _cancelButton,
                _closeButton,
                _typewriter);

            _runner = new AIInputRequestRunner(
                _session,
                _view,
                new FallbackDialogueProvider(),
                TryGetGameContext,
                OnRequestFinished,
                this);

            _view.SetPanelVisible(false);
            _view.BindButtons(OnSendClicked, CancelRequest, CloseDialogue);

            if (_loadConfigOnAwake) InitializeService();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<AIDialogueRequestedEvent>(
                OnAIDialogueRequested);
            _hotkeys.Attach(Keyboard.current);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<AIDialogueRequestedEvent>(
                OnAIDialogueRequested);
            _hotkeys.Detach();
        }

        private void OnDestroy()
        {
            _view.UnbindButtons(OnSendClicked, CancelRequest, CloseDialogue);
            _view.StopTyping();
            _session.Dispose();

            if (_dialogueService != null)
            {
                _dialogueService.Dispose();
                _dialogueService = null;
            }

            _isInitialized = false;
        }

        private void Update()
        {
            if (!_session.IsOpen) return;

            _hotkeys.Poll();

            if (_hotkeys.EscapePressed)
            {
                CloseDialogue();
                return;
            }

            // 逐字动画播放期间，任意点击或按键先用于跳过动画，
            // 本次输入不再触发提交，避免误发。
            if (_hotkeys.SkipPressed && _view.IsTyping)
            {
                _view.CompleteTyping();
                return;
            }

            if (_hotkeys.SubmitPressed) OnSendClicked();
        }

        private void LateUpdate()
        {
            if (!_hotkeys.TakeRefocusRequest()) return;

            if (_session.IsOpen && !_session.IsRequesting) _view.FocusInput();
        }

        private void OnRequestFinished()
        {
            if (_session.IsOpen) _hotkeys.RequestRefocus();
        }

        /// <summary>
        /// 创建 AI 对话使用的提示词构建器：
        /// 在默认 public_ 规则之外，仅额外开放三个结局达成变量。
        /// </summary>
        public static PromptBuilder CreateDialoguePromptBuilder()
        {
            return new PromptBuilder(PromptBuilder.EndingStoryVariableKeys);
        }

        /// <summary>
        /// 初始化 AI 对话服务。配置缺失时状态栏只显示简短中文提示，
        /// 含本机路径的详情只写入日志。
        /// </summary>
        public bool InitializeService()
        {
            if (_isInitialized) return true;

            if (!LLMConfig.TryLoad(
                out LLMConfig config,
                out string error,
                out string detail))
            {
                _view.SetStatus(error);
                Debug.LogWarning(
                    $"[AIInputPresenter] LLM 配置加载失败：{error}（{detail}）",
                    this);
                return false;
            }

            try
            {
                _dialogueService = new LLMDialogueService(
                    config,
                    new DialogueHistory(),
                    CreateDialoguePromptBuilder());
                _isInitialized = true;
                _view.SetStatus("AI 对话服务已就绪。");
                return true;
            }
            catch (Exception exception)
            {
                _view.SetStatus("AI 服务初始化失败。");
                Debug.LogException(exception, this);
                return false;
            }
        }

        private void OnAIDialogueRequested(AIDialogueRequestedEvent evt)
        {
            if (evt.NpcData == null)
            {
                Debug.LogWarning("[AIInputPresenter] 收到空的 NPC 人设数据。", this);
                return;
            }

            OpenDialogue(evt.NpcData);
        }

        /// <summary>
        /// 打开指定 NPC 的 AI 对话面板；会取消在途请求并切换当前 NPC。
        /// </summary>
        public void OpenDialogue(NPCDialogueData npc)
        {
            if (_session.IsDisposed || npc == null) return;

            // 无论当前是否正在请求，都让之前的请求失效并恢复输入。
            CancelRequest();

            if (!npc.Validate(out string error))
            {
                _view.SetStatus($"NPC 配置无效：{error}");
                return;
            }

            bool opened = _session.Open(npc);

            _view.SetSpeaker(npc.NpcName);
            _view.SetPanelVisible(true);
            _view.ShowReply(npc.InitialGreeting);
            _view.ClearInput();
            _view.SetInputInteractable(true);
            _view.SetStatus(_isInitialized ? "可以开始交谈。" : "AI 服务尚未就绪，请检查配置。");
            _view.RefreshButtons(_session.IsRequesting, _session.CurrentNpc != null);
            _hotkeys.RequestRefocus();

            // 只在面板真正打开时发布一次。
            if (opened) EventBus.Raise(new DialogueOpenedEvent());
        }

        /// <summary>
        /// 关闭 AI 对话面板（关闭按钮或 ESC）。
        /// 只发布 DialogueAbortedEvent，不发布 DialogueClosedEvent，
        /// 避免误推进 TalkToNPC 任务。
        /// </summary>
        public void CloseDialogue()
        {
            CancelRequest();
            _view.StopTyping();

            bool wasOpen = _session.Close();
            _view.SetPanelVisible(false);

            if (wasOpen) EventBus.Raise(new DialogueAbortedEvent());
        }

        /// <summary>
        /// 取消当前请求，使请求代次立即失效；不关闭对话面板。
        /// </summary>
        public void CancelRequest()
        {
            if (_session.CancelRequest())
            {
                _view.SetStatus("对话请求已取消。");
            }

            _view.SetInputInteractable(true);
            _view.RefreshButtons(_session.IsRequesting, _session.CurrentNpc != null);
        }

        private void OnSendClicked()
        {
            if (_session.IsDisposed || _session.IsRequesting) return;

            NPCDialogueData npc = _session.CurrentNpc;

            if (npc == null)
            {
                _view.SetStatus("当前没有正在交谈的 NPC。");
                return;
            }

            if (_inputField == null)
            {
                _view.SetStatus("输入框未配置。");
                return;
            }

            string playerInput = _inputField.text;

            if (string.IsNullOrWhiteSpace(playerInput))
            {
                _view.SetStatus("请输入对话内容。");
                // Enter 提交空内容时输入框可能已失焦，下一帧把焦点还回去。
                _hotkeys.RequestRefocus();
                return;
            }

            if (!_isInitialized && !InitializeService())
            {
                // AI 服务不可用时仍可通过本地备用回复继续对话。
                if (_runner.ShowFallbackReply(npc)) _view.ClearInput();
                return;
            }

            _ = _runner.RunAsync(_dialogueService, npc, playerInput.Trim());
        }

        private GameContext TryGetGameContext()
        {
            if (_narrativePresenter == null)
            {
                Debug.LogWarning("[AIInputPresenter] 未配置 NarrativePresenter。", this);
                return null;
            }

            if (!_narrativePresenter.TryGetGameContext(out GameContext context))
            {
                Debug.LogWarning("[AIInputPresenter] 无法获取当前游戏上下文。", this);
                return null;
            }

            return context;
        }
    }
}
