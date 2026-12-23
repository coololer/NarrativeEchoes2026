using System;
using System.Collections.Generic;
using NarrativeEchoes.Narrative;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

namespace NarrativeEchoes.Editor.NarrativeGraph
{
    /// <summary>
    /// 右键创建叙事节点时使用的节点类型搜索菜单。
    /// </summary>
    public sealed class NarrativeNodeSearchWindow : ScriptableObject, ISearchWindowProvider
    {
        private Action<Type> _onNodeTypeSelected;

        /// <summary>
        /// 设置选中节点类型后的回调。
        /// </summary>
        public void Initialize(Action<Type> onNodeTypeSelected)
        {
            _onNodeTypeSelected = onNodeTypeSelected;
        }

        /// <summary>
        /// 生成可创建的七种叙事节点菜单项。
        /// </summary>
        public List<SearchTreeEntry> CreateSearchTree(SearchWindowContext context)
        {
            return new List<SearchTreeEntry>
            {
                new SearchTreeGroupEntry(new GUIContent("创建叙事节点"), 0),
                new SearchTreeEntry(new GUIContent("Start"))
                {
                    level = 1,
                    userData = typeof(StartNode)
                },
                new SearchTreeEntry(new GUIContent("Dialogue"))
                {
                    level = 1,
                    userData = typeof(DialogueNode)
                },
                new SearchTreeEntry(new GUIContent("Choice"))
                {
                    level = 1,
                    userData = typeof(ChoiceNode)
                },
                new SearchTreeEntry(new GUIContent("Condition"))
                {
                    level = 1,
                    userData = typeof(ConditionNode)
                },
                new SearchTreeEntry(new GUIContent("Event"))
                {
                    level = 1,
                    userData = typeof(EventNode)
                },
                new SearchTreeEntry(new GUIContent("Jump"))
                {
                    level = 1,
                    userData = typeof(JumpNode)
                },
                new SearchTreeEntry(new GUIContent("End"))
                {
                    level = 1,
                    userData = typeof(EndNode)
                }
            };
        }

        /// <summary>
        /// 把选中的菜单项转换为节点类型回调。
        /// </summary>
        public bool OnSelectEntry(SearchTreeEntry entry, SearchWindowContext context)
        {
            if (entry == null || !(entry.userData is Type nodeType))
            {
                return false;
            }

            _onNodeTypeSelected?.Invoke(nodeType);
            return true;
        }
    }
}
