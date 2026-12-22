using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor;
using NarrativeEchoes.Narrative;
using UnityEditor.UIElements;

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
            rootVisualElement.Add(toolbar);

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
            if (_saveButton != null)
            {
                _saveButton.SetEnabled(_currentGraphData != null);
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
        }
        //窗口禁用时取消监听
        private void OnDisable()
        {
            Selection.selectionChanged -= OnSeletionChanged;
        }
        //project窗口选中对象发生时调用
        private void OnSeletionChanged()
        {
            RefreshSelectedGraph();
        }
        /// <summary>
        /// 保存当前正在编辑的叙事图
        /// </summary>
        private void SaveCurrentGraph()
        {
            GraphSaveUtility.Save(_currentGraphData);
        }
    }
}