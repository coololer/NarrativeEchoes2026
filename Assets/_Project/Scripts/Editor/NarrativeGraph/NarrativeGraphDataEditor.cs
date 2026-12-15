using System;
using UnityEditor;
using UnityEngine;
using NarrativeEchoes.Narrative;

namespace NarrativeEchoes.Editor.NarrativeGraph
{
    /// <summary>
    /// 为 NarrativeGraphData 提供多态节点创建与编辑界面。
    /// </summary>
    [CustomEditor(typeof(NarrativeGraphData))]
    public sealed class NarrativeGraphDataEditor : UnityEditor.Editor
    {
        private SerializedProperty _narrativeIdProperty;
        private SerializedProperty _startNodeIdProperty;
        private SerializedProperty _nodesProperty;

        private void OnEnable()
        {
            _narrativeIdProperty = serializedObject.FindProperty("NarrativeId");
            _startNodeIdProperty = serializedObject.FindProperty("StartNodeId");
            _nodesProperty = serializedObject.FindProperty("Nodes");
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(_narrativeIdProperty);
            EditorGUILayout.PropertyField(_startNodeIdProperty);

            EditorGUILayout.Space(8);

            DrawNodeList();

            serializedObject.ApplyModifiedProperties();
        }

        /// <summary>
        /// 绘制节点列表。
        /// </summary>
        private void DrawNodeList()
        {
            EditorGUILayout.LabelField("Narrative Nodes", EditorStyles.boldLabel);

            for (int i = 0; i < _nodesProperty.arraySize; i++)
            {
                SerializedProperty nodeProperty = _nodesProperty.GetArrayElementAtIndex(i);

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);

                if (nodeProperty.managedReferenceValue == null)
                {
                    EditorGUILayout.LabelField($"Element {i} (未创建)");

                    EditorGUILayout.BeginHorizontal();

                    if (GUILayout.Button("创建节点类型"))
                    {
                        ShowNodeTypeMenu(i);
                    }

                    if (GUILayout.Button("删除", GUILayout.Width(60)))
                    {
                        _nodesProperty.DeleteArrayElementAtIndex(i);
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.EndVertical();
                        break;
                    }

                    EditorGUILayout.EndHorizontal();
                }
                else
                {
                    EditorGUILayout.BeginHorizontal();

                    EditorGUILayout.LabelField($"Element {i}", EditorStyles.boldLabel);

                    if (GUILayout.Button("删除", GUILayout.Width(60)))
                    {
                        _nodesProperty.DeleteArrayElementAtIndex(i);
                        EditorGUILayout.EndHorizontal();
                        EditorGUILayout.EndVertical();
                        break;
                    }

                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.PropertyField(nodeProperty, GUIContent.none, true);
                }

                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.Space(5);

            if (GUILayout.Button("＋ 添加节点"))
            {
                ShowNodeTypeMenu(-1);
            }
        }

        /// <summary>
        /// 显示可创建的节点类型。
        /// </summary>
        private void ShowNodeTypeMenu(int index)
        {
            GenericMenu menu = new GenericMenu();

            AddNodeMenuItem<StartNode>(menu, index);
            AddNodeMenuItem<DialogueNode>(menu, index);
            AddNodeMenuItem<ChoiceNode>(menu, index);
            AddNodeMenuItem<ConditionNode>(menu, index);
            AddNodeMenuItem<EventNode>(menu, index);
            AddNodeMenuItem<JumpNode>(menu, index);
            AddNodeMenuItem<EndNode>(menu, index);

            menu.ShowAsContext();
        }

        private void AddNodeMenuItem<T>(GenericMenu menu, int index)
            where T : NarrativeNode, new()
        {
            menu.AddItem(new GUIContent(typeof(T).Name), false, () => CreateNode(typeof(T), index));
        }

        /// <summary>
        /// 创建指定类型的节点实例。
        /// </summary>
        private void CreateNode(Type nodeType, int index)
        {
            serializedObject.Update();

            if (index < 0)
            {
                index = _nodesProperty.arraySize;
                _nodesProperty.arraySize++;
            }

            SerializedProperty nodeProperty = _nodesProperty.GetArrayElementAtIndex(index);

            nodeProperty.managedReferenceValue = Activator.CreateInstance(nodeType);

            serializedObject.ApplyModifiedProperties();

            EditorUtility.SetDirty(target);
        }
    }
}