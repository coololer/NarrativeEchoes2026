using NarrativeEchoes.Narrative;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace NarrativeEchoes.Editor.NarrativeGraph
{
    /// <summary>
    /// 叙事图编辑器窗口 负责创建和管理主画布
    /// </summary>
    public sealed class NarrativeGraphWindow : EditorWindow
    {
        private NarrativeGraphView _graphView;
        //当前正在编辑的叙事图资产
        private NarrativeGraphData _currentGraphData;
        private ToolbarButton _saveButton;
        private ToolbarButton _validateButton;
        private VisualElement _validationPanel;
        /// <summary>
        /// 打开叙事图编辑器窗口
        /// </summary>
        [MenuItem("Tools/Narrative Echoes/GraphView Graph")]
        private static void Open()
        {
            GetWindow<NarrativeGraphWindow>("Narrative Graph");
        }
        //创建窗口的UI视觉树
        private void CreateGUI()
        {
            rootVisualElement.Clear();
            //创建顶部工具栏
            Toolbar toolbar = new Toolbar();
            _saveButton = new ToolbarButton(SaveCurrentGraph)
            {
                text = "保存叙事图"
            };
            //默认禁用，选中叙事图资产后再启用
            _saveButton.SetEnabled(false);
            toolbar.Add(_saveButton);
            _validateButton = new ToolbarButton(ValidateCurrentGraph)
            {
                text = "Validate Graph"
            };
            _validateButton.SetEnabled(false);
            toolbar.Add(_validateButton);

            rootVisualElement.Add(toolbar);
            _validationPanel = new VisualElement();

            // 提取颜色变量，避免重复 new Color
            Color bgColor = new Color(0.16f, 0.17f, 0.20f);
            Color borderColor = new Color(0.32f, 0.34f, 0.38f);

            _validationPanel.style.backgroundColor = bgColor;

            // 统一设置边框宽度和颜色
            _validationPanel.style.borderBottomWidth = 1;
            _validationPanel.style.borderTopWidth = 1;
            _validationPanel.style.borderLeftWidth = 1;
            _validationPanel.style.borderRightWidth = 1;

            _validationPanel.style.borderBottomColor = borderColor;
            _validationPanel.style.borderTopColor = borderColor;
            _validationPanel.style.borderLeftColor = borderColor;
            _validationPanel.style.borderRightColor = borderColor;

            _validationPanel.style.paddingLeft = 8;
            _validationPanel.style.paddingRight = 8;
            _validationPanel.style.paddingTop = 6;
            _validationPanel.style.paddingBottom = 6;
            _validationPanel.style.maxHeight = 180;
            _validationPanel.style.display = DisplayStyle.None;
            rootVisualElement.Add(_validationPanel);

            _graphView = new NarrativeGraphView();
            _graphView.style.flexGrow = 1f;
            rootVisualElement.Add(_graphView);

            RefreshSelectedGraph();
        }
        /// <summary>
        /// 获取project窗口当前选中的叙事图资产
        /// </summary>
        private void RefreshSelectedGraph()
        {
            _currentGraphData = Selection.activeObject as NarrativeGraphData;

            // 切换资产后旧的校验结果已失效，先清空面板
            ClearValidationPanel();

            if (_saveButton != null)
            {
                _saveButton.SetEnabled(_currentGraphData != null);
            }
            if (_validateButton != null)
            {
                _validateButton.SetEnabled(_currentGraphData != null);
            }
            if (_graphView != null)
            {
                _graphView.PopulateView(_currentGraphData);
            }
            if (_currentGraphData == null)
            {
                titleContent = new GUIContent("Narrative Graph");
                Debug.Log("当前未选中NarrativeGraphData 资产");
                return;
            }
            titleContent = new GUIContent(
                $"NarrativeGraph-  {_currentGraphData.name}");
            Debug.Log(
                $"NarrativeGraph 已选择叙事图：{_currentGraphData.name}");
        }
        //窗口启用时监听project选中对象变化
        private void OnEnable()
        {
            Selection.selectionChanged += OnSeletionChanged;
            Undo.undoRedoPerformed += OnUndoRedoPerformed;
        }
        //窗口禁用时取消监听
        private void OnDisable()
        {
            Selection.selectionChanged -= OnSeletionChanged;
            Undo.undoRedoPerformed -= OnUndoRedoPerformed;
        }
        //project窗口选中对象发生时调用
        private void OnSeletionChanged()
        {
            RefreshSelectedGraph();
        }
        /// <summary>
        /// 撤销或重做后资产数据已回滚，按当前资产数据重建画布。
        /// </summary>
        private void OnUndoRedoPerformed()
        {
            if (_graphView == null)
            {
                return;
            }

            _graphView.PopulateView(_currentGraphData);
            ClearValidationPanel();
        }
        /// <summary>
        /// 清空并隐藏校验结果面板。
        /// </summary>
        private void ClearValidationPanel()
        {
            if (_validationPanel == null)
            {
                return;
            }

            _validationPanel.Clear();
            _validationPanel.style.display = DisplayStyle.None;
        }
        /// <summary>
        /// 格式化校验问题关联的节点位置，全局问题不带节点前缀。
        /// </summary>
        private static string FormatIssueLocation(NarrativeGraphValidator.Issue issue)
        {
            return string.IsNullOrWhiteSpace(issue.NodeId)
                ? string.Empty
                : $"[{issue.NodeId}] ";
        }
        /// <summary>
        /// 保存当前正在编辑的叙事图
        /// </summary>
        private void SaveCurrentGraph()
        {
            GraphSaveUtility.Save(_currentGraphData);
        }
        /// <summary>
        /// 验证当前正在编辑的叙事图。
        /// </summary>
        private void ValidateCurrentGraph()
        {
            if (_currentGraphData == null)
            {
                Debug.LogWarning("当前没有选中的叙事图。");
                return;
            }

            var issues = NarrativeGraphValidator.Validate(_currentGraphData);

            int errorCount = 0;
            int warningCount = 0;

            foreach (var issue in issues)
            {
                string location = FormatIssueLocation(issue);

                if (issue.Level == NarrativeGraphValidator.Severity.Error)
                {
                    errorCount++;
                    Debug.LogError($"[Narrative Graph] {location}{issue.Message}", _currentGraphData);
                }
                else
                {
                    warningCount++;
                    Debug.LogWarning($"[Narrative Graph] {location}{issue.Message}", _currentGraphData);
                }
            }

            Debug.Log($"叙事图验证完成：{errorCount} 个错误，{warningCount} 个警告。", _currentGraphData);
            UpdateValidationPanel(issues, errorCount, warningCount);
        }

        /// <summary>
        /// 更新叙事图验证结果面板。
        /// </summary>
        private void UpdateValidationPanel(List<NarrativeGraphValidator.Issue> issues, int errorCount, int warningCount)
        {
            if (_validationPanel == null)
                return;

            _validationPanel.Clear();
            _validationPanel.style.display = DisplayStyle.Flex;

            Label summaryLabel = new Label($"验证完成：{errorCount} 个错误，{warningCount} 个警告。");
            summaryLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
            summaryLabel.style.marginBottom = 4;
            summaryLabel.style.color = Color.white;
            summaryLabel.style.fontSize = 13;
            _validationPanel.Add(summaryLabel);

            // 问题条目放进滚动视图，条目较多时可在面板内滚动
            ScrollView issueScrollView = new ScrollView(ScrollViewMode.Vertical);
            issueScrollView.style.flexGrow = 1;
            issueScrollView.style.maxHeight = 138;
            issueScrollView.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            issueScrollView.verticalScrollerVisibility = ScrollerVisibility.Auto;
            _validationPanel.Add(issueScrollView);

            foreach (var issue in issues)
            {
                string severity = issue.Level == NarrativeGraphValidator.Severity.Error ? "[Error]" : "[Warning]";

                Button issueButton = new Button(() =>
                {
                    if (_graphView != null)
                    {
                        _graphView.FocusNodeById(issue.NodeId);
                    }
                });

                issueButton.text = $"{severity} {FormatIssueLocation(issue)}{issue.Message}";
                issueButton.style.whiteSpace = WhiteSpace.Normal;
                issueButton.style.marginBottom = 2;
                issueButton.style.unityTextAlign = TextAnchor.MiddleLeft;
                issueButton.style.color = issue.Level == NarrativeGraphValidator.Severity.Error
                    ? new Color(1f, 0.42f, 0.42f)
                    : new Color(1f, 0.75f, 0.35f);
                issueButton.style.fontSize = 12;

                // 没有关联节点的全局问题不可点击
                issueButton.SetEnabled(!string.IsNullOrWhiteSpace(issue.NodeId));

                issueScrollView.Add(issueButton);
            }
        }
    }
}