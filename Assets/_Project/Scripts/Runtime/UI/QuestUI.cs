using System.Collections.Generic;
using System.Text;
using NarrativeEchoes.Core;
using NarrativeEchoes.Quest;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NarrativeEchoes.UI
{
    /// <summary>
    /// 任务面板：列表默认只显示「名称 + 状态」，点选某一行之后才在下方展开详情。
    /// 只读数据、只转发命令——能否提交读 QuestRuntime.State，改状态一律调用 QuestManager，
    /// 本类不持有任何进度副本，刷新时整体重读。
    /// 刷新由 QuestChangedEvent 驱动，不在 Update 里轮询。
    /// </summary>
    public class QuestUI : MonoBehaviour, IPointerClickHandler
    {
        [Header("数据")]
        [SerializeField]
        [Tooltip("任务数据的唯一来源。UI 不缓存状态，每次都向它重读")]
        private QuestManager _questManager;

        [Header("视图")]
        [SerializeField]
        [Tooltip("任务列表：一行一个任务，格式为「名称  状态」，行首 > 标记当前选中；点行选中")]
        private TMP_Text _listText;

        [SerializeField]
        [Tooltip("详情：任务名称、描述、各目标进度、状态、奖励")]
        private TMP_Text _detailText;

        [SerializeField]
        [Tooltip("提交按钮：只在选中任务处于待提交状态时可点")]
        private Button _turnInButton;

        private readonly StringBuilder _builder = new StringBuilder(512);

        // 当前显示详情的任务 ID。任务不存在时 Refresh 会重选
        private string _selectedQuestId = string.Empty;

        // 最近一次提交的结果，追加在详情末尾；切换任务时清空
        private string _lastMessage = string.Empty;

        // 按钮上的文字，运行时从子节点取一次
        private TMP_Text _turnInLabel;

        private void OnEnable()
        {
            if (_turnInButton != null)
            {
                _turnInLabel = _turnInButton.GetComponentInChildren<TMP_Text>(true);
                _turnInButton.onClick.AddListener(OnTurnInClicked);
            }

            EventBus.Subscribe<QuestChangedEvent>(OnQuestChanged);
            Refresh();
        }

        private void OnDisable()
        {
            // 与 OnEnable 成对：面板被关闭或场景切换都会走到这里
            EventBus.Unsubscribe<QuestChangedEvent>(OnQuestChanged);

            if (_turnInButton != null)
                _turnInButton.onClick.RemoveListener(OnTurnInClicked);
        }

        private void OnQuestChanged(QuestChangedEvent evt)
        {
            Refresh();
        }

        /// <summary>
        /// 整体重读并刷新三个区域。事件只当作「变了」的信号，
        /// 具体状态与进度一律从 QuestManager 现取，避免事件携带的数据过期。
        /// </summary>
        private void Refresh()
        {
            if (_questManager == null)
            {
                // 漏配时面板保持空白，留痕说明原因，而不是静默显示「无任务」
                Debug.LogError("[任务UI] 未绑定 QuestManager", this);
                SetButtonInteractable(false);
                return;
            }

            QuestRuntime selected = ResolveSelection();
            RefreshList(selected);
            RefreshDetail(selected);
            RefreshButton(selected);
        }

        /// <summary>
        /// 决定详情区显示哪个任务。默认折叠：没有任何任务被点选时返回 null。
        /// 选中项在多次刷新之间保持，任务进度变化不会把玩家正在看的任务换掉。
        /// </summary>
        private QuestRuntime ResolveSelection()
        {
            if (_questManager == null || string.IsNullOrEmpty(_selectedQuestId)) return null;

            QuestRuntime kept = _questManager.GetQuestRuntime(_selectedQuestId);
            if (kept == null)
            {
                // 选中的任务已不在表里（被移除或 ID 变更），退回折叠态而不是继续显示旧内容
                _selectedQuestId = string.Empty;
                _lastMessage = string.Empty;
            }

            return kept;
        }

        private void RefreshList(QuestRuntime selected)
        {
            if (_listText == null) return;

            _builder.Clear();
            bool wroteAny = false;

            foreach (QuestRuntime runtime in _questManager.Quests)
            {
                if (wroteAny) _builder.Append('\n');
                wroteAny = true;

                // 整行包成 link：点击时用 TMP 的链接几何定位命中的行，直接拿到 questId。
                // 列表是一个 TMP_Text 而不是逐行按钮，按行号反推会把换行与字体度量绑进代码。
                _builder.Append("<link=\"").Append(runtime.Data.QuestId).Append("\">");

                // "> " 是唯一的选中线索：详情区只显示一个任务，不给标记就分不清是哪一个
                if (ReferenceEquals(runtime, selected)) _builder.Append("> ");

                _builder.Append(runtime.Data.Title).Append("  ");
                _builder.Append(DescribeState(runtime.State));
                _builder.Append("</link>");
            }

            if (!wroteAny)
                _builder.Append("（暂无已接取的任务）");

            _listText.text = _builder.ToString();
        }

        /// <summary>
        /// 点选列表中的任务行。命中哪一行的 link 就切换哪个任务：
        /// 未展开的展开，已展开的收起。点空白处不改变当前状态。
        /// </summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            string questId = ResolveLinkAt(eventData.position, eventData.pressEventCamera);
            SelectQuest(questId);
        }

        /// <summary>
        /// 屏幕坐标处命中的任务 ID。Overlay 画布下 camera 为 null，
        /// Screen Space - Camera 时由 PointerEventData 带上，两者都直接透传。
        /// </summary>
        private string ResolveLinkAt(Vector2 screenPosition, Camera camera)
        {
            if (_listText == null) return null;

            int linkIndex = TMP_TextUtilities.FindIntersectingLink(_listText, screenPosition, camera);
            if (linkIndex < 0) return null;

            TMP_LinkInfo linkInfo = _listText.textInfo.linkInfo[linkIndex];
            return linkInfo.GetLinkID();
        }

        /// <summary>
        /// 点选任务：未展开则展开，已展开则收起。再点一次同一行等于折叠，
        /// 否则面板只能被撑开、收不回去。供点击与测试调用。
        /// </summary>
        public void SelectQuest(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return;

            // 先确认任务真的存在，避免点了残留 link（列表与点击之间刚被刷新）时详情空转
            if (_questManager == null || _questManager.GetQuestRuntime(questId) == null) return;

            _selectedQuestId = questId == _selectedQuestId ? string.Empty : questId;
            _lastMessage = string.Empty;
            Refresh();
        }

        private void RefreshDetail(QuestRuntime selected)
        {
            if (_detailText == null) return;

            if (selected == null)
            {
                // 折叠态要区分「还没接任务」和「接了但没点选」，否则玩家会以为界面坏了
                _detailText.text = _questManager.Quests.Count == 0
                    ? "（暂无已接取的任务）"
                    : "点击上方任务名称查看详情";
                return;
            }

            QuestData data = selected.Data;

            _builder.Clear();
            _builder.Append("任务名称：").Append(data.Title).Append('\n');
            _builder.Append("任务描述：\n").Append(data.Description).Append('\n');
            _builder.Append("任务目标：\n");

            IReadOnlyList<QuestObjectiveRuntime> objectives = selected.Objectives;
            if (objectives.Count == 0)
            {
                // 空目标在运行时永远无法完成，必须显式提示，否则会被当成「界面没刷新」
                _builder.Append("（未配置目标，该任务无法完成）\n");
            }
            else
            {
                for (int i = 0; i < objectives.Count; i++)
                {
                    QuestObjectiveRuntime objective = objectives[i];
                    _builder.Append(DescribeObjectiveState(objective)).Append(' ');
                    _builder.Append(objective.Data.Description).Append(' ');
                    _builder.Append(objective.CurrentAmount).Append(" / ");
                    _builder.Append(objective.RequiredAmount).Append('\n');
                }
            }

            _builder.Append("任务状态：").Append(DescribeState(selected.State));

            IReadOnlyList<QuestRewardRuntime> rewards = selected.Rewards;
            if (rewards.Count > 0)
            {
                _builder.Append("\n任务奖励：");
                for (int i = 0; i < rewards.Count; i++)
                {
                    if (i > 0) _builder.Append('、');
                    // 优先显示物品 DisplayName，未登记时由 QuestManager 回退 ItemId
                    _builder.Append(_questManager.GetRewardDisplayName(rewards[i].Data.ItemId))
                        .Append(" ×")
                        // 用 RequiredAmount 而不是 Data.Amount：配置写 0 时实际按 1 发放，
                        // 显示配置原值会让玩家以为能拿到 0 个
                        .Append(rewards[i].RequiredAmount);
                }
            }

            if (_lastMessage.Length > 0)
                _builder.Append('\n').Append(_lastMessage);

            _detailText.text = _builder.ToString();
        }

        private void RefreshButton(QuestRuntime selected)
        {
            // 可点与否只由状态决定：其余情况点了也只会得到 NotCompleted，
            // 提前置灰比让玩家点一次再读日志更直接
            bool canTurnIn = selected != null && selected.State == QuestState.ReadyToTurnIn;
            SetButtonInteractable(canTurnIn);

            if (_turnInLabel != null)
                _turnInLabel.text = "提交任务";
        }

        private void SetButtonInteractable(bool interactable)
        {
            if (_turnInButton != null)
                _turnInButton.interactable = interactable;
        }

        /// <summary>
        /// 提交按钮。成败都要刷新：成功会改状态，失败可能是背包放不下奖励，
        /// 此时奖励账目已有变化，界面上的进度必须跟上。
        /// </summary>
        private void OnTurnInClicked()
        {
            if (_questManager == null || string.IsNullOrEmpty(_selectedQuestId)) return;

            QuestOperationResult result = _questManager.TurnInQuest(_selectedQuestId);
            _lastMessage = result == QuestOperationResult.Success
                ? "已提交，奖励已发放。"
                : "提交失败：" + DescribeResult(result);

            Debug.Log($"[任务UI] 提交 {_selectedQuestId}：{result}");
            Refresh();
        }

        /// <summary>
        /// 单个目标的进度标签。三态而不是「完成 / 未完成」两态：
        /// 0/3 与 2/3 都算未完成，但前者还没动、后者已经在推进，
        /// 合并成一种标签玩家就看不出哪个目标需要先去处理。
        /// </summary>
        private static string DescribeObjectiveState(QuestObjectiveRuntime objective)
        {
            if (objective == null) return "[未完成]";
            if (objective.IsCompleted) return "[已完成]";
            return objective.CurrentAmount > 0 ? "[进行中]" : "[未完成]";
        }

        /// <summary>任务状态的中文名。枚举名直接上屏对玩家没有意义，映射是表现层的职责。</summary>
        private static string DescribeState(QuestState state)
        {
            switch (state)
            {
                case QuestState.Locked: return "未解锁";
                case QuestState.Available: return "可接取";
                case QuestState.InProgress: return "进行中";
                case QuestState.ReadyToTurnIn: return "待提交";
                case QuestState.Completed: return "已完成";
                case QuestState.Failed: return "已失败";
                default: return state.ToString();
            }
        }

        /// <summary>提交失败原因。背包满这类可恢复情况要给出行动指引，不能只说「失败」。</summary>
        private static string DescribeResult(QuestOperationResult result)
        {
            switch (result)
            {
                case QuestOperationResult.InvalidConfig: return "任务 ID 无效";
                case QuestOperationResult.QuestNotFound: return "任务不存在";
                case QuestOperationResult.AlreadyAccepted: return "任务已接取";
                case QuestOperationResult.AlreadyCompleted: return "任务已完成";
                case QuestOperationResult.AlreadyFailed: return "任务已失败";
                case QuestOperationResult.NotCompleted: return "目标尚未全部完成";
                case QuestOperationResult.RewardNotGranted: return "背包放不下奖励，请先腾出空间";
                case QuestOperationResult.InvalidTransition: return "当前状态不允许提交";
                default: return result.ToString();
            }
        }
    }
}
