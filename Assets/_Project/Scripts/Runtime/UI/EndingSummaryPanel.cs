using System.Collections.Generic;
using NarrativeEchoes.Core;
using NarrativeEchoes.Narrative;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 结局摘要面板：收到 EndingReachedEvent 后立刻经 WindowManager 锁定输入，
    /// 等待结局演出完成（EndingStageCompletedEvent）再显示标题、结语、当前存档达成数量
    /// 与已达成结局名称。只读 EndingSummaryCatalog 与当前 GameContext，
    /// 不修改任何剧情变量或存档；点击「继续探索」后恢复相机并解除流程锁。
    /// 本组件挂在始终激活的常驻对象上，面板根节点默认隐藏。
    /// </summary>
    public sealed class EndingSummaryPanel : MonoBehaviour
    {
        [Header("面板引用")]
        [SerializeField]
        private GameObject _panelRoot;

        [SerializeField]
        private TMP_Text _titleText;

        [SerializeField]
        private TMP_Text _descriptionText;

        [SerializeField]
        private TMP_Text _unlockCountText;

        [SerializeField]
        private TMP_Text _reachedEndingNamesText;

        [SerializeField]
        private Button _continueButton;

        [Header("系统引用")]
        [SerializeField]
        private NarrativePresenter _narrativePresenter;

        [SerializeField]
        private DuskCourtEndingStager _endingStager;

        [SerializeField]
        private WindowManager _windowManager;

        private string _pendingEndingId = string.Empty;
        private bool _waitingForStage;
        private bool _isShown;
        private bool _continueInProgress;

        /// <summary>摘要面板当前是否处于显示状态。</summary>
        public bool IsShown => _isShown;

        /// <summary>是否正在等待结局演出完成。</summary>
        public bool IsWaitingForStage => _waitingForStage;

        /// <summary>当前等待显示的结局 ID，没有待显示结局时为空串。</summary>
        public string PendingEndingId => _pendingEndingId;

        private void OnEnable()
        {
            EventBus.Subscribe<EndingReachedEvent>(OnEndingReached);
            EventBus.Subscribe<EndingStageCompletedEvent>(OnStageCompleted);

            if (_continueButton != null)
            {
                // 先移除再添加，重复启用不会叠加监听
                _continueButton.onClick.RemoveListener(ContinueExploring);
                _continueButton.onClick.AddListener(ContinueExploring);
            }
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EndingReachedEvent>(OnEndingReached);
            EventBus.Unsubscribe<EndingStageCompletedEvent>(OnStageCompleted);

            if (_continueButton != null)
            {
                _continueButton.onClick.RemoveListener(ContinueExploring);
            }

            _pendingEndingId = string.Empty;
            _waitingForStage = false;
            _isShown = false;
            _continueInProgress = false;

            if (_panelRoot != null && _panelRoot.activeSelf)
            {
                _panelRoot.SetActive(false);
            }
        }

        private void Update()
        {
            if (!_waitingForStage)
            {
                return;
            }

            // 演出组件在等待期间被停用或销毁时不再无限等待，直接按当前结局显示
            if (_endingStager == null || !_endingStager.isActiveAndEnabled)
            {
                _waitingForStage = false;
                ShowSummary(_pendingEndingId);
            }
        }

        private void OnEndingReached(EndingReachedEvent evt)
        {
            if (!EndingSummaryCatalog.TryGet(evt.EndingId, out _, out _))
            {
                Debug.LogWarning(
                    "[EndingSummaryPanel] 未登记的结局 ID，已忽略：" + evt.EndingId);
                return;
            }

            if (_windowManager != null)
            {
                _windowManager.SetEndingSequenceActive(true);
            }

            // 新结局覆盖旧 pending：先收起当前摘要面板，再等待本次演出结束
            HidePanel();
            _continueInProgress = false;
            _pendingEndingId = evt.EndingId;

            if (_endingStager == null || !_endingStager.isActiveAndEnabled)
            {
                // 没有演出组件（或无演出能力的场景）：安全跳过等待直接显示
                _waitingForStage = false;
                ShowSummary(_pendingEndingId);
                return;
            }

            _waitingForStage = true;
        }

        private void OnStageCompleted(EndingStageCompletedEvent evt)
        {
            if (!_waitingForStage)
            {
                return;
            }

            if (!string.Equals(
                evt.EndingId,
                _pendingEndingId,
                System.StringComparison.Ordinal))
            {
                return;
            }

            _waitingForStage = false;
            ShowSummary(_pendingEndingId);
        }

        /// <summary>
        /// 用只读目录填充并显示摘要面板。未知结局 ID 只告警不显示原始 ID。
        /// </summary>
        private void ShowSummary(string endingId)
        {
            if (!EndingSummaryCatalog.TryGet(
                endingId,
                out string title,
                out string description))
            {
                Debug.LogWarning(
                    "[EndingSummaryPanel] 无法显示未登记的结局：" + endingId);
                return;
            }

            GameContext context = null;

            if (_narrativePresenter != null &&
                !_narrativePresenter.TryGetGameContext(out context))
            {
                // 场景依赖未齐全时回退到只读的已创建上下文（可能为空）
                context = _narrativePresenter.Context;
            }

            int reachedCount = EndingSummaryCatalog.GetReachedEndingCount(context);
            IReadOnlyList<string> reachedNames =
                EndingSummaryCatalog.GetReachedEndingNames(context);

            if (_titleText != null)
            {
                _titleText.text = title;
            }

            if (_descriptionText != null)
            {
                _descriptionText.text = description;
            }

            if (_unlockCountText != null)
            {
                _unlockCountText.text = "当前存档结局：" + reachedCount + " / 3";
            }

            if (_reachedEndingNamesText != null)
            {
                _reachedEndingNamesText.text = reachedNames.Count > 0
                    ? "已达成结局：" + string.Join("、", reachedNames)
                    : "已达成结局：尚未达成";
            }

            _isShown = true;
            _continueInProgress = false;
            SetPanelVisible(true);
        }

        /// <summary>
        /// 「继续探索」：收起面板、清理等待状态、恢复演出前记录的相机状态，
        /// 最后解除结局流程输入锁。重复点击安全。
        /// </summary>
        public void ContinueExploring()
        {
            if (_continueInProgress)
            {
                return;
            }

            _continueInProgress = true;
            _pendingEndingId = string.Empty;
            _waitingForStage = false;
            _isShown = false;

            SetPanelVisible(false);

            if (_endingStager != null)
            {
                _endingStager.RestoreFollowCamera();
            }

            if (_windowManager != null)
            {
                _windowManager.SetEndingSequenceActive(false);
            }
        }

        private void HidePanel()
        {
            _isShown = false;
            SetPanelVisible(false);
        }

        private void SetPanelVisible(bool visible)
        {
            if (_windowManager != null)
            {
                if (visible)
                {
                    _windowManager.ShowEndingSummaryPanel();
                }
                else
                {
                    _windowManager.HideEndingSummaryPanel();
                }

                return;
            }

            if (_panelRoot != null && _panelRoot.activeSelf != visible)
            {
                _panelRoot.SetActive(visible);
            }
        }
    }
}
